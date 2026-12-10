"""Server-authorized Admin operations. Role is read from DB, never supplied by the client."""
import json,os,secrets
from fastapi import APIRouter,Header,HTTPException
from pydantic import BaseModel,Field
from app.auth import _extract_bearer, _notify_session_replaced, new_session_id
from app.db import get_conn
from app.defaults import default_save_data
from app.admin_seed import BOOTSTRAP_HASH,BOOTSTRAP_SALT
router=APIRouter(prefix='/api/admin',tags=['administration'])
PLAYABLE=('Extreme','Unicorn','StrikeRouge')
ITEMS={'fcore','xp_chip','credit_cache','supply_crate','assault_module','bulwark_module','thruster_module','core_case','data_archive','credit_vault','frontline_crate','breaker_module','defense_module','precision_module','balanced_module','repair_gel','overdrive_amp'}


def provision_admin():
    """Explicit deployment opt-in; keeps any existing admin profile and player id."""
    if os.getenv('GUNDAM_ENABLE_BOOTSTRAP_ADMIN')!='1':return
    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute('SELECT pg_advisory_xact_lock(hashtext(%s));',('bootstrap_admin',))
            cur.execute('SELECT player_id FROM accounts WHERE username_lower = %s;',('admin',));existing=cur.fetchone()
            pid=existing['player_id'] if existing else 'acc_'+secrets.token_hex(6)
            cur.execute("""INSERT INTO accounts (player_id,username_lower,username_display,password_hash,password_salt,commander_name,tutorial_status,role)
                VALUES (%s,'admin','admin',%s,%s,'Admin','skipped','admin')
                ON CONFLICT (username_lower) DO UPDATE SET password_hash=EXCLUDED.password_hash,password_salt=EXCLUDED.password_salt,role='admin';""",(pid,BOOTSTRAP_HASH,BOOTSTRAP_SALT))
            cur.execute('INSERT INTO players (player_id,commander_name,save_data,version) VALUES (%s,%s,%s::jsonb,1) ON CONFLICT (player_id) DO NOTHING;',(pid,'Admin',json.dumps(default_save_data('Admin'))))


def require_admin(authorization):
    identity=_extract_bearer(authorization)
    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute('SELECT player_id, role FROM accounts WHERE player_id = %s;',(identity['pid'],));row=cur.fetchone()
    if not row or row.get('role')!='admin':raise HTTPException(403,'ADMIN_REQUIRED')
    return identity

class Command(BaseModel):
    operation:str=Field(max_length=32)
    target:str=Field(default='',max_length=64)
    amount:int=Field(default=0,ge=0,le=1000000)
    expectedVersion:int=Field(ge=0)


def apply_command(data,operation,target,amount):
    # Work on a copy: a rejected command cannot mutate even an in-memory profile.
    data=json.loads(json.dumps(data))
    if operation=='currency':
        if target not in ('credits','crystals','fCores'):raise HTTPException(400,'ADMIN_INVALID_TARGET')
        data[target]=min(2_000_000_000,max(0,int(data.get(target,0)))+amount)
    elif operation=='unlock':
        units=data.setdefault('gundams',[])
        for unit in PLAYABLE:
            if unit not in units:units.append(unit)
    elif operation=='item':
        if target not in ITEMS:raise HTTPException(400,'ADMIN_INVALID_TARGET')
        if target=='fcore':data['fCores']=min(2000000000,int(data.get('fCores',0))+amount)
        else:
            stacks=data.setdefault('items',[]);stack=next((s for s in stacks if s['id']==target),None)
            if stack is None:
                if 1+sum(1 for s in stacks if s.get('count',0)>0)>=data.get('inventorySlots',10):raise HTTPException(400,'ADMIN_INVENTORY_FULL')
                stack={'id':target,'count':0};stacks.append(stack)
            stack['count']=min(9999,max(0,int(stack['count']))+amount)
    elif operation=='level':
        if target not in PLAYABLE or not 1<=amount<=21:raise HTTPException(400,'ADMIN_INVALID_TARGET')
        if target not in data.get('gundams',[]):raise HTTPException(400,'ADMIN_UNIT_LOCKED')
        units=data.setdefault('units',[]);unit=next((u for u in units if u['id']==target),None)
        if unit is None:unit={'id':target};units.append(unit)
        unit.update(rank=amount-1,hpPoints=0,atkPoints=0,defPoints=0,spdPoints=0)
    elif operation=='stages':
        stages=data.setdefault('clearedStages',[])
        for key in ['challenge:'+str(i) for i in range(5)]+[f'{m}-{lv}' for m in range(1,7) for lv in range(1,6)]+[f'CH-{m}' for m in range(1,7)]:
            if key not in stages:stages.append(key)
    else:raise HTTPException(400,'ADMIN_INVALID_COMMAND')
    return data

@router.get('/capabilities')
def capabilities(authorization:str|None=Header(default=None)):
    identity=require_admin(authorization);return {'playerId':identity['pid'],'role':'admin'}


@router.post('/accounts/{username}/grant-admin')
def grant_admin(username:str,authorization:str|None=Header(default=None)):
    """An existing administrator grants test tools without replacing account data."""
    identity=require_admin(authorization)
    changed=False
    sid=new_session_id()
    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute('SELECT player_id,username_display,role FROM accounts WHERE username_lower = %s FOR UPDATE;',(username.strip().lower(),))
            account=cur.fetchone()
            if not account:raise HTTPException(404,'AUTH_ACCOUNT_NOT_FOUND')
            if account.get('role')!='admin':
                cur.execute('UPDATE accounts SET role = %s, session_id = %s WHERE player_id = %s;',('admin',sid,account['player_id']))
                cur.execute("INSERT INTO transactions (player_id,tx_type,summary,payload) VALUES (%s,'admin',%s,%s::jsonb);",(identity['pid'],'Granted admin test tools',json.dumps({'targetPlayerId':account['player_id'],'username':account['username_display']})))
                changed=True
    if changed:_notify_session_replaced(account['player_id'],sid)
    return {'username':account['username_display'],'role':'admin','reloginRequired':changed}

@router.post('/command')
def command(body:Command,authorization:str|None=Header(default=None)):
    identity=require_admin(authorization);pid=identity['pid']
    with get_conn() as conn:
        with conn.cursor() as cur:
            cur.execute('SELECT pg_advisory_xact_lock(hashtext(%s));',(pid,))
            cur.execute('SELECT player_id,commander_name,save_data,version FROM players WHERE player_id = %s FOR UPDATE;',(pid,));row=cur.fetchone()
            if not row:raise HTTPException(404,'AUTH_ACCOUNT_NOT_FOUND')
            # These set-union operations are safe against the latest locked save.
            # A stale client must not prevent unlocking maps, or overwrite newer
            # currency/inventory. Other mutations still require an exact version.
            rebased=row['version']!=body.expectedVersion
            if rebased and body.operation not in ('stages','unlock'):raise HTTPException(409,'SAVE_VERSION_CONFLICT')
            data=apply_command(row['save_data'],body.operation,body.target,body.amount)
            version=row['version']+1
            cur.execute('UPDATE players SET save_data=%s::jsonb,version=%s,updated_at=NOW() WHERE player_id=%s;',(json.dumps(data),version,pid))
            cur.execute("INSERT INTO transactions (player_id,tx_type,summary,payload) VALUES (%s,'admin',%s,%s::jsonb);",(pid,body.operation+' '+body.target,json.dumps(body.model_dump())))
    return {'saveData':data,'version':version,'role':'admin','rebased':rebased}
