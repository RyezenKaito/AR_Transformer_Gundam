"""Contract tests: use a private DB adapter, never a live account/database."""
import asyncio
import importlib
import json
import os
from pathlib import Path
import sys
import types
import unittest
from unittest.mock import patch
from datetime import datetime, timezone
from fastapi import HTTPException
from fastapi.testclient import TestClient

sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from test_auth_integration import MemoryDatabase


class BetaDatabase(MemoryDatabase):
    def execute(self, query, params=()):
        sql=' '.join(query.lower().split());self.row=None
        if sql.startswith('select pg_advisory'):return
        if sql.startswith('select version from players'):
            self.row=self.players.get(params[0]);return
        if sql.startswith('select player_id, commander_name, save_data'):
            self.row=self.players.get(params[0]);return
        if sql.startswith('insert into players'):
            pid,name,data,*expected=params
            current=self.players.get(pid);version=current['version']+1 if current else 1
            self.row=dict(player_id=pid,commander_name=name,save_data=json.loads(data),version=version,updated_at=datetime.now(timezone.utc))
            self.players[pid]=self.row;return
        if sql.startswith('insert into transactions'):return
        if sql.startswith('insert into feedback_reports'):self.row={'id':1};return
        super().execute(query,params)


class BetaSecurityTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.db=BetaDatabase();stub=types.ModuleType('app.db');stub.get_conn=cls.db.connect
        stub.close_pool=stub.init_pool=stub.init_schema=lambda:None
        sys.modules['app.db']=stub
        cls.api=importlib.import_module('app.main')
        cls.api.get_conn=cls.db.connect
        cls.client=TestClient(cls.api.app)

    def setUp(self):
        self.db.players.clear();self.owner={'Authorization':'Bearer '+self.api._extract_bearer.__globals__['issue_token']('beta_a','tester')}
        self.api.room_store.rooms.clear()

    def test_defaults_shared_and_fresh_lists_independent(self):
        from app.auth import _default_account_save
        from app.defaults import default_save_data
        self.assertIs(_default_account_save,default_save_data)
        a,b=default_save_data(),default_save_data();a['gundams'].append('Unicorn')
        self.assertEqual(['Extreme'],b['gundams']);self.assertEqual(2,b['fCores']);self.assertEqual(4,b['schema'])

    def test_profile_requires_bearer_and_matching_owner(self):
        for suffix in ['', '/victory']:
            if suffix:
                response=self.client.post('/api/player/beta_a'+suffix,json={'claimId':'x','credits':1,'fCores':0})
            else:response=self.client.get('/api/player/beta_a')
            self.assertEqual(401,response.status_code)
        self.assertEqual(403,self.client.get('/api/player/beta_b',headers=self.owner).status_code)
        self.assertEqual(403,self.client.put('/api/player/beta_b',headers=self.owner,json={'expectedVersion':0,'saveData':{}}).status_code)

    def test_version_conflict_preserves_remote_save(self):
        from app.defaults import default_save_data
        data=default_save_data();data['credits']=1900
        response=self.client.put('/api/player/beta_a',headers=self.owner,json={'expectedVersion':0,'saveData':data})
        self.assertEqual(200,response.status_code,response.text);self.assertEqual(1,response.json()['version'])
        data['credits']=0
        stale=self.client.put('/api/player/beta_a',headers=self.owner,json={'expectedVersion':0,'saveData':data})
        self.assertEqual(409,stale.status_code);self.assertEqual(1900,self.db.players['beta_a']['save_data']['credits'])
        good=self.client.put('/api/player/beta_a',headers=self.owner,json={'expectedVersion':1,'saveData':data})
        self.assertEqual(2,good.json()['version'])

    def test_admin_endpoints_reject_absent_key(self):
        with patch.dict(os.environ,{'GUNDAM_ADMIN_KEY':'beta-test-only'}):
            self.assertEqual(403,self.client.put('/api/config',json={}).status_code)
            self.assertEqual(403,self.client.post('/api/player/beta_a/gift',json={}).status_code)
            self.assertEqual(403,self.client.get('/api/players').status_code)
            self.assertEqual(403,self.client.get('/api/transactions').status_code)
            self.assertEqual(403,self.client.post('/api/admin/provision-account',json={'username':'phucadmin','password':'secret123','unlockAll':True}).status_code)

    def test_feedback_ownership_and_payload_limits(self):
        payload={'playerId':'beta_a','description':'Test report','diagnostics':'No live data'}
        self.assertEqual(401,self.client.post('/api/feedback',json=payload).status_code)
        self.assertEqual(200,self.client.post('/api/feedback',headers=self.owner,json=payload).status_code)
        payload['playerId']='beta_b'
        self.assertEqual(403,self.client.post('/api/feedback',headers=self.owner,json=payload).status_code)

    def test_room_ownership_capacity_and_host_transfer(self):
        issue=self.api._extract_bearer.__globals__['issue_token']
        self.assertEqual(401,self.client.post('/api/rooms',json={'playerId':'beta_a'}).status_code)
        response=self.client.post('/api/rooms',headers=self.owner,json={'playerId':'beta_a','unitId':'Extreme'})
        self.assertEqual(200,response.status_code,response.text);code=response.json()['room']['code']
        self.assertEqual(403,self.client.post(f'/api/rooms/{code}/join',headers=self.owner,json={'playerId':'spoofed'}).status_code)
        for name in ['beta_b','beta_c','beta_d']:
            headers={'Authorization':'Bearer '+issue(name,name)}
            result=self.client.post(f'/api/rooms/{code}/join',headers=headers,json={'playerId':name,'unitId':'Extreme'})
            self.assertEqual(200,result.status_code,result.text)
        headers={'Authorization':'Bearer '+issue('beta_e','extra')}
        self.assertEqual(409,self.client.post(f'/api/rooms/{code}/join',headers=headers,json={'playerId':'beta_e'}).status_code)
        left=self.client.post(f'/api/rooms/{code}/leave',headers=self.owner,json={'playerId':'beta_a'})
        self.assertEqual('beta_b',left.json()['room']['hostPlayerId'])
        self.assertEqual(404,self.client.get('/api/rooms/INVALID').status_code)

    def test_challenge_room_is_bound_to_host_map_and_tiers_unlock_in_order(self):
        issue=self.api._extract_bearer.__globals__['issue_token'];guest={'Authorization':'Bearer '+issue('beta_b','beta_b')}
        room=self.client.post('/api/rooms',headers=self.owner,json={'playerId':'beta_a','mode':'CHALLENGE','stageId':'CH-01'}).json()['room']
        self.assertEqual('CH-1',room['stageId'])
        wrong=self.client.post(f"/api/rooms/{room['code']}/join",headers=guest,json={'playerId':'beta_b','expectedMode':'CHALLENGE','expectedStageId':'CH-6'})
        self.assertEqual(409,wrong.status_code);self.assertEqual('ROOM_STAGE_MISMATCH',wrong.json()['errorCode'])
        ok=self.client.post(f"/api/rooms/{room['code']}/join",headers=guest,json={'playerId':'beta_b','expectedMode':'CHALLENGE','expectedStageId':'CH-1'})
        self.assertEqual(200,ok.status_code,ok.text)
        init=dict(playerId='beta_b',maxHp=100,stageId='CH-6',enemies=[])
        self.assertEqual(409,self.client.post(f"/api/rooms/{room['code']}/battle/init",headers=guest,json=init).status_code)
        locked=self.client.post('/api/rooms',headers=self.owner,json={'playerId':'beta_a','mode':'CHALLENGE','stageId':'CH-3'})
        self.assertEqual(403,locked.status_code);self.assertEqual('CHALLENGE_LOCKED',locked.json()['errorCode'])
        self.db.players['beta_a']=dict(player_id='beta_a',save_data={'clearedStages':['CH-1','CH-2']},version=1)
        self.assertEqual(200,self.client.post('/api/rooms',headers=self.owner,json={'playerId':'beta_a','mode':'CHALLENGE','stageId':'CH-3'}).status_code)

    def test_story_room_cannot_skip_route_or_tutorial_requirements(self):
        payload={'playerId':'beta_a','mode':'STORY','stageId':'2-1'}
        response=self.client.post('/api/rooms',headers=self.owner,json=payload)
        self.assertEqual(403,response.status_code);self.assertEqual('STORY_LOCKED',response.json()['errorCode'])
        self.db.players['beta_a']=dict(player_id='beta_a',save_data={'tutorialStatus':2,'tutorialFlags':['done_battle','done_shop','done_equip']},version=1)
        self.assertEqual(200,self.client.post('/api/rooms',headers=self.owner,json=payload).status_code)
        payload['stageId']='2-2'
        self.assertEqual(403,self.client.post('/api/rooms',headers=self.owner,json=payload).status_code)

    def test_admin_role_does_not_implicitly_unlock_challenge(self):
        self.db.accounts.setdefault('beta_a',{'player_id':'beta_a'})['role']='admin'
        response=self.client.post('/api/rooms',headers=self.owner,json={'playerId':'beta_a','mode':'CHALLENGE','stageId':'CH-3'})
        self.assertEqual(403,response.status_code)
        self.db.players['beta_a']=dict(player_id='beta_a',save_data={'clearedStages':['CH-01','CH-02']},version=1)
        self.assertEqual(200,self.client.post('/api/rooms',headers=self.owner,json={'playerId':'beta_a','mode':'CHALLENGE','stageId':'CH-3'}).status_code)

    def test_pvp_room_is_limited_to_two_real_players(self):
        issue=self.api._extract_bearer.__globals__['issue_token']
        response=self.client.post('/api/rooms',headers=self.owner,json={'playerId':'beta_a','mode':'PVP ARENA','stageId':'PVP_ARENA','unitId':'Extreme','maxPlayers':4})
        self.assertEqual(200,response.status_code,response.text)
        room=response.json()['room'];self.assertEqual(2,room['maxPlayers'])
        for index,name in enumerate(['beta_b','beta_c']):
            result=self.client.post(f"/api/rooms/{room['code']}/join",headers={'Authorization':'Bearer '+issue(name,name)},json={'playerId':name,'unitId':'Unicorn'})
            self.assertEqual(200 if index==0 else 409,result.status_code,result.text)
            if index==1:self.assertEqual('ROOM_FULL',result.json()['errorCode'])
        # Any PvP spelling is still capped at two players.
        lower=self.client.post('/api/rooms',headers=self.owner,json={'playerId':'beta_a','mode':'pvp arena','stageId':'PVP_ARENA','maxPlayers':4}).json()['room']
        self.assertEqual(2,lower['maxPlayers']);self.assertEqual('PVP ARENA',lower['mode'])

    def test_two_authenticated_websockets_receive_room_updates(self):
        issue=self.api._extract_bearer.__globals__['issue_token'];other={'Authorization':'Bearer '+issue('beta_b','beta_b')}
        with self.client.websocket_connect('/ws/beta_a',headers=self.owner) as a:
            self.assertEqual('connected',a.receive_json()['event'])
            with self.client.websocket_connect('/ws/beta_b',headers=other) as b:
                self.assertEqual('connected',b.receive_json()['event'])
                room=self.client.post('/api/rooms',headers=self.owner,json={'playerId':'beta_a'}).json()['room']
                self.assertEqual('room_updated',a.receive_json()['event'])
                self.client.post('/api/rooms/'+room['code']+'/join',headers=other,json={'playerId':'beta_b'})
                self.assertEqual(2,a.receive_json()['room']['playerCount'])
                self.assertEqual(2,b.receive_json()['room']['playerCount'])

    def test_two_spectators_receive_each_skill_hit_and_boss_damage_immediately(self):
        issue=self.api._extract_bearer.__globals__['issue_token']
        guest={'Authorization':'Bearer '+issue('beta_b','beta_b')}
        room=self.client.post('/api/rooms',headers=self.owner,json={'playerId':'beta_a','stageId':'CH-1'}).json()['room']
        code=room['code'];base=f'/api/rooms/{code}/battle'
        self.assertEqual(200,self.client.post(f'/api/rooms/{code}/join',headers=guest,json={'playerId':'beta_b'}).status_code)
        self.assertEqual(200,self.client.post(f'/api/rooms/{code}/launch',headers=self.owner,json={'playerId':'beta_a'}).status_code)
        with self.client.websocket_connect('/ws/beta_a',headers=self.owner) as a:
            self.assertEqual('connected',a.receive_json()['event'])
            with self.client.websocket_connect('/ws/beta_b',headers=guest) as b:
                self.assertEqual('connected',b.receive_json()['event'])
                def post(path,body,headers=self.owner):
                    response=self.client.post(base+path,headers=headers,json=body)
                    self.assertEqual(200,response.status_code,response.text)
                    first,second=a.receive_json(),b.receive_json()
                    self.assertEqual('battle_sync',first['event']);self.assertEqual(first,second)
                    self.assertEqual(response.json()['battle']['seq'],second['battle']['seq'])
                    return second
                for pid,headers in [('beta_a',self.owner),('beta_b',guest)]:
                    post('/init',{'playerId':pid,'maxHp':600,'maxArmor':180,'stageId':'CH-1','enemies':[{'index':0,'maxHp':1000,'maxArmor':200}]},headers)
                action=post('/action',{'playerId':'beta_a','skillSlot':2,'skillName':'Beam Magnum'})
                self.assertEqual('beta_a',action['action']['actorId'])
                hp=action['battle']['enemies'][0]['hp']
                hit=post('/hit',{'playerId':'beta_a','damage':70,'armorDamage':20,'skillSlot':2})
                self.assertEqual(hp-70,hit['battle']['enemies'][0]['hp'])
                self.assertEqual(180,hit['battle']['enemies'][0]['armor'])
                boss=post('/action',{'playerId':'beta_a','actorRole':'BOSS','skillSlot':1,'skillName':'Boss Strike'})
                self.assertEqual('BOSS',boss['action']['actorRole'])
                hurt=post('/self',{'playerId':'beta_a','hp':510,'maxHp':600,'armor':120,'maxArmor':180})
                host=next(p for p in hurt['battle']['players'] if p['playerId']=='beta_a')
                ally=next(p for p in hurt['battle']['players'] if p['playerId']=='beta_b')
                self.assertEqual((510,120),(host['hp'],host['armor']))
                self.assertEqual(600,ally['hp'])
                self.assertEqual(hp-70,hurt['battle']['enemies'][0]['hp'])

    def test_coop_snapshot_is_frozen_and_one_knocked_out_pilot_is_not_squad_defeat(self):
        issue=self.api._extract_bearer.__globals__['issue_token'];guest={'Authorization':'Bearer '+issue('beta_b','beta_b')}
        room=self.client.post('/api/rooms',headers=self.owner,json={'playerId':'beta_a','stageId':'CH-1'}).json()['room']
        code=room['code'];base=f'/api/rooms/{code}/battle'
        self.client.post(f'/api/rooms/{code}/join',headers=guest,json={'playerId':'beta_b'})
        self.client.post(f'/api/rooms/{code}/launch',headers=self.owner,json={'playerId':'beta_a'})
        for pid,headers in [('beta_a',self.owner),('beta_b',guest)]:
            response=self.client.post(base+'/init',headers=headers,json={'playerId':pid,'maxHp':600,'maxArmor':180,'stageId':'CH-1','enemies':[{'index':0,'maxHp':1000}]})
            self.assertEqual(200,response.status_code,response.text)
        snapshot=self.api.room_store.battle_state(code)
        hp=snapshot['enemies'][0]['hp']
        hit=self.client.post(base+'/hit',headers=self.owner,json={'playerId':'beta_a','damage':70})
        self.assertEqual(hp-70,hit.json()['battle']['enemies'][0]['hp'])
        self.assertEqual(hp,snapshot['enemies'][0]['hp'])
        first=self.client.post(base+'/self',headers=self.owner,json={'playerId':'beta_a','hp':0,'maxHp':600,'armor':0,'maxArmor':180})
        self.assertEqual('',first.json()['battle']['winner'])
        self.assertEqual(600,snapshot['players'][0]['hp'])
        second=self.client.post(base+'/self',headers=guest,json={'playerId':'beta_b','hp':0,'maxHp':600,'armor':0,'maxArmor':180})
        self.assertEqual('SQUAD_DEFEAT',second.json()['battle']['winner'])

    def test_launch_requires_at_least_two_players(self):
        room=self.client.post('/api/rooms',headers=self.owner,json={'playerId':'beta_a','mode':'PVP ARENA','stageId':'PVP_ARENA','serverCode':'S1'}).json()['room']
        solo=self.client.post(f"/api/rooms/{room['code']}/launch",headers=self.owner,json={'playerId':'beta_a'})
        self.assertEqual(409,solo.status_code)
        self.assertEqual('ROOM_MIN_PLAYERS_REQUIRED',solo.json().get('errorCode'))

    def test_server_isolation_blocks_pvp_and_campaign_across_servers_but_allows_boss_challenge_cross_server(self):
        issue=self.api._extract_bearer.__globals__['issue_token']
        s2_headers={'Authorization':'Bearer '+issue('beta_b','beta_b')}

        # 1) PvP room on S1 is hidden from S2 and rejects S2 join
        pvp=self.client.post('/api/rooms',headers=self.owner,json={'playerId':'beta_a','mode':'PVP ARENA','stageId':'PVP_ARENA','serverCode':'S1'}).json()['room']
        self.assertFalse(pvp['crossServer'])
        self.assertEqual('S1',pvp['serverCode'])
        s1_list=self.client.get('/api/rooms?mode=PVP%20ARENA&serverCode=S1').json()['rooms']
        s2_list=self.client.get('/api/rooms?mode=PVP%20ARENA&serverCode=S2').json()['rooms']
        self.assertTrue(any(r['code']==pvp['code'] for r in s1_list))
        self.assertFalse(any(r['code']==pvp['code'] for r in s2_list))
        join_pvp=self.client.post(f"/api/rooms/{pvp['code']}/join",headers=s2_headers,json={'playerId':'beta_b','expectedMode':'PVP ARENA','serverCode':'S2'})
        self.assertEqual(409,join_pvp.status_code)
        self.assertEqual('ROOM_SERVER_MISMATCH',join_pvp.json().get('errorCode'))

        # 2) Story Campaign (small stage 1-1) on S1 is hidden from S2 and rejects S2 join
        camp=self.client.post('/api/rooms',headers=self.owner,json={'playerId':'beta_a','mode':'CAMPAIGN','stageId':'1-1','serverCode':'S1'}).json()['room']
        self.assertFalse(camp['crossServer'])
        s2_camp=self.client.get('/api/rooms?mode=CAMPAIGN&serverCode=S2').json()['rooms']
        self.assertFalse(any(r['code']==camp['code'] for r in s2_camp))
        join_camp=self.client.post(f"/api/rooms/{camp['code']}/join",headers=s2_headers,json={'playerId':'beta_b','expectedMode':'CAMPAIGN','expectedStageId':'1-1','serverCode':'S2'})
        self.assertEqual(409,join_camp.status_code)
        self.assertEqual('ROOM_SERVER_MISMATCH',join_camp.json().get('errorCode'))

        # 3) Challenge Boss (CH-1) on S1 IS cross-server: visible to S2 and S2 can join & launch!
        boss=self.client.post('/api/rooms',headers=self.owner,json={'playerId':'beta_a','mode':'CHALLENGE','stageId':'CH-1','serverCode':'S1'}).json()['room']
        self.assertTrue(boss['crossServer'])
        s2_boss=self.client.get('/api/rooms?mode=CHALLENGE&serverCode=S2').json()['rooms']
        self.assertTrue(any(r['code']==boss['code'] for r in s2_boss))
        join_boss=self.client.post(f"/api/rooms/{boss['code']}/join",headers=s2_headers,json={'playerId':'beta_b','expectedMode':'CHALLENGE','expectedStageId':'CH-1','serverCode':'S2'})
        self.assertEqual(200,join_boss.status_code,join_boss.text)
        members=join_boss.json()['room']['members']
        self.assertEqual(['S1','S2'],[m['serverCode'] for m in members])
        launched=self.client.post(f"/api/rooms/{boss['code']}/launch",headers=self.owner,json={'playerId':'beta_a'})
        self.assertEqual(200,launched.status_code,launched.text)


if __name__=='__main__':unittest.main(verbosity=2)
