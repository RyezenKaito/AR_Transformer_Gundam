"""Admin contract tests use an isolated DB adapter and never reach a real server."""
import json,sys,unittest,importlib
from pathlib import Path
from unittest.mock import patch
from fastapi import FastAPI
from fastapi.testclient import TestClient
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from test_auth_integration import MemoryDatabase

class AdminDB(MemoryDatabase):
    def __init__(self):super().__init__();self.audit=[]
    def execute(self,query,params=()):
        sql=' '.join(query.lower().split());self.row=None
        if sql.startswith('select pg_advisory'):return
        if sql.startswith('insert into accounts') and "'admin'" in sql:
            pid,pw,salt=params
            acc=self.accounts.get(pid,{})
            acc.update(player_id=pid,username_lower='admin',username_display='admin',password_hash=pw,password_salt=salt,commander_name='Admin',tutorial_status='skipped',tutorial_flags=[],role='admin')
            self.accounts[pid]=acc;return
        if sql.startswith('insert into players'):
            pid,name,data=params
            if pid not in self.players:self.players[pid]=dict(player_id=pid,commander_name=name,save_data=json.loads(data),version=1)
            return
        if sql.startswith('select player_id,commander_name,save_data,version'):
            self.row=self.players.get(params[0]);return
        if sql.startswith('update players set save_data'):
            data,version,pid=params;self.players[pid].update(save_data=json.loads(data),version=version);return
        if sql.startswith('insert into transactions'):self.audit.append(params);return
        super().execute(query,params)

class AdminTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.admin=importlib.import_module('app.administration');cls.auth=importlib.import_module('app.auth');cls.app=FastAPI();cls.app.include_router(cls.admin.router);cls.app.include_router(cls.auth.router)
    def setUp(self):
        from app.defaults import default_save_data
        self.db=AdminDB();self.db.accounts['a']=dict(player_id='a',role='admin');self.db.accounts['u']=dict(player_id='u',role='user')
        self.db.players['a']=dict(player_id='a',commander_name='Admin',save_data=default_save_data(),version=1)
        self.db.players['u']=dict(player_id='u',commander_name='User',save_data=default_save_data(),version=1)
        self.patcher=patch.object(self.admin,'get_conn',self.db.connect);self.patcher.start();self.addCleanup(self.patcher.stop)
        self.client=TestClient(self.app);self.headers={'Authorization':'Bearer '+self.auth.issue_token('a','admin','admin')}
    def command(self,operation,target='',amount=0,version=1,headers=None):return self.client.post('/api/admin/command',headers=self.headers if headers is None else headers,json=dict(operation=operation,target=target,amount=amount,expectedVersion=version))
    def test_server_checks_role_not_username_or_token_claim_alone(self):
        self.assertEqual(401,self.command('currency','credits',100,headers={}).status_code)
        forged_role={'Authorization':'Bearer '+self.auth.issue_token('u','admin','admin')}
        self.assertEqual(403,self.command('currency','credits',100,headers=forged_role).status_code)
        self.db.accounts['a']['role']='user'
        self.assertEqual(403,self.command('unlock').status_code)
    def test_currency_own_profile_only_atomic_version_and_audit(self):
        r=self.command('currency','credits',10000);self.assertEqual(200,r.status_code,r.text);self.assertEqual(11500,r.json()['saveData']['credits'])
        self.assertEqual(1500,self.db.players['u']['save_data']['credits']);self.assertEqual(1,len(self.db.audit))
        self.assertEqual(409,self.command('currency','crystals',200).status_code);self.assertEqual(100,self.db.players['a']['save_data']['crystals'])
    def test_unlock_items_and_levels_are_validated(self):
        self.assertEqual(400,self.command('level','Unicorn',21).status_code)
        self.assertEqual(200,self.command('unlock').status_code)
        r=self.command('level','Unicorn',21,2);self.assertEqual(20,r.json()['saveData']['units'][0]['rank'])
        self.assertEqual(400,self.command('item','not-an-item',1,3).status_code)
        self.assertEqual(200,self.command('item','xp_chip',30,3).status_code)
        self.assertEqual(422,self.command('currency','credits',-1,4).status_code)
    def test_admin_unlock_covers_native_campaign_and_challenge_catalog(self):
        result=self.command('stages')
        self.assertEqual(200,result.status_code,result.text)
        stages=result.json()['saveData']['clearedStages']
        self.assertTrue(all(f'{m}-{lv}' in stages for m in range(1,7) for lv in range(1,6)))
        self.assertTrue(all(f'CH-{m}' in stages for m in range(1,7)))

    def test_provision_keeps_existing_profile_and_password_is_hashed(self):
        from app.admin_seed import BOOTSTRAP_HASH,BOOTSTRAP_SALT
        self.assertTrue(self.auth.verify_password('admin@2005',BOOTSTRAP_HASH,BOOTSTRAP_SALT));self.assertFalse(self.auth.verify_password('wrong',BOOTSTRAP_HASH,BOOTSTRAP_SALT))
        self.db.accounts['a'].update(username_lower='admin',username_display='admin')
        self.db.players['a']['save_data']['credits']=4567
        with patch.dict('os.environ',{'GUNDAM_ENABLE_BOOTSTRAP_ADMIN':'1'}):self.admin.provision_admin()
        self.assertEqual(4567,self.db.players['a']['save_data']['credits']);self.assertEqual('admin',self.db.accounts['a']['role'])
        self.assertNotEqual('admin@2005',self.db.accounts['a']['password_hash'])

if __name__=='__main__':unittest.main()
