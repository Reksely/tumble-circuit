import json,os,re,subprocess,time,urllib.request
from pathlib import Path
root=Path(__file__).resolve().parent.parent
out=Path(os.environ.get('TC_SMOKE_OUTPUT',str(root/'Verification/network-smoke')));out.mkdir(parents=True,exist_ok=True)
api=os.environ.get('TC_SMOKE_API','http://127.0.0.1:59435')
binary=os.environ.get('TC_SMOKE_BINARY',str(root/'Builds/macOS/Tumble Circuit.app/Contents/MacOS/Tumble Circuit'))
def request(method,path,token=None,body=None):
 headers={'Content-Type':'application/json'} if method in ('POST','PATCH') else {'Accept':'application/json'}
 if token:headers['Authorization']='Bearer '+token
 payload=json.dumps(body if body is not None else {}).encode() if method in ('POST','PATCH') else None
 with urllib.request.urlopen(urllib.request.Request(api+path,data=payload,headers=headers,method=method),timeout=15) as r:return json.load(r)
def private_json(path,value):
 descriptor=os.open(path,os.O_WRONLY|os.O_CREAT|os.O_TRUNC,0o600)
 with os.fdopen(descriptor,'w') as f:json.dump(value,f)
public=os.environ.get('TC_SMOKE_PUBLIC')=='1'
capacity=int(os.environ.get('TC_SMOKE_CAPACITY','2'));bot_fill=os.environ.get('TC_SMOKE_BOT_FILL')=='1'
if not 2<=capacity<=32:raise ValueError('Smoke capacity must be 2–32')
playlist=json.loads(os.environ.get('TC_SMOKE_PLAYLIST','[5]'));mode=os.environ.get('TC_SMOKE_MODE','knockout')
human_count=int(os.environ.get('TC_SMOKE_HUMANS','2'))
if human_count not in (1,2) or (human_count==1 and not public):raise ValueError('Solo smoke requires a public queue')
players=[request('POST','/v1/auth/guest',body={'name':name}) for name in ('Network Host','Network Guest')[:human_count]]
if public:
 for p in players:room=request('POST','/v1/queue',p['accessToken'],{'mode':mode})
 queued_at=time.monotonic()
 while not room.get('match'):
  if time.monotonic()-queued_at>90:raise TimeoutError('Public queue did not allocate within 90 seconds')
  for p in players:request('POST','/v1/parties/'+room['id']+'/heartbeat',p['accessToken'])
  time.sleep(2);room=request('GET','/v1/party',players[0]['accessToken'])['party']
else:
 room=request('POST','/v1/parties',players[0]['accessToken'],{'mode':mode,'maxPlayers':capacity,'playlist':playlist,'botFill':bot_fill,'abilities':False})
 request('POST','/v1/parties/join',players[1]['accessToken'],{'code':room['code']})
 for p in players:request('POST','/v1/parties/'+room['id']+'/ready',p['accessToken'],{'ready':True})
 request('POST','/v1/parties/'+room['id']+'/start',players[0]['accessToken'])
room=request('GET','/v1/party',players[0]['accessToken'])['party'];match=room['match']['id'];print('SMOKE_MATCH',match,flush=True)
started=time.monotonic();children=[];logs=[];finished=False
try:
 while time.monotonic()-started<100:
  connection=request('GET','/v1/matches/'+match,players[0]['accessToken'])
  if connection['state']=='playing':break
  if connection['state']=='cancelled':raise RuntimeError('Allocation cancelled')
  time.sleep(1)
 else:raise TimeoutError('No allocation')
 for index,p in enumerate(players):
  connection=request('GET','/v1/matches/'+match,p['accessToken'])
  path=out/('connection-'+str(index)+'.json');private_json(path,connection)
  env=dict(os.environ);env['TC_API_URL']=api;env['TC_SMOKE_CONNECTION_FILE']=str(path);env['TC_CLIENT_PROFILE']='network-smoke-'+str(index)
  stdout=open(out/('client-'+str(index)+'.stdout.log'),'w');logs.append(stdout)
  child=subprocess.Popen([binary,'-batchmode','-nographics','-logFile',str(out/('client-'+str(index)+'.unity.log')),'-job-worker-count','2'],env=env,stdout=stdout,stderr=subprocess.STDOUT)
  children.append(child);print('SMOKE_CLIENT',index,'PID',child.pid,flush=True)
 heartbeat=0;reconnected=False
 while time.monotonic()-started<420:
  if os.environ.get('TC_SMOKE_RECONNECT')=='1' and not reconnected and time.monotonic()-started>=15:
   children[0].terminate();children[0].wait(timeout=10)
   private_json(out/'connection-0.json',request('GET','/v1/matches/'+match,players[0]['accessToken']))
   env=dict(os.environ);env['TC_API_URL']=api;env['TC_SMOKE_CONNECTION_FILE']=str(out/'connection-0.json');env['TC_CLIENT_PROFILE']='network-smoke-0'
   stdout=open(out/'client-0-reconnect.stdout.log','w');logs.append(stdout)
   children[0]=subprocess.Popen([binary,'-batchmode','-nographics','-logFile',str(out/'client-0-reconnect.unity.log'),'-job-worker-count','2'],env=env,stdout=stdout,stderr=subprocess.STDOUT)
   reconnected=True;print('SMOKE_RECONNECTED_CLIENT',children[0].pid,flush=True)
  if any(c.poll() is not None for c in children):raise RuntimeError('A client exited before match completion')
  if time.monotonic()-heartbeat>10:
   for p in players:request('POST','/v1/parties/'+room['id']+'/heartbeat',p['accessToken'])
   heartbeat=time.monotonic()
  connections=[request('GET','/v1/matches/'+match,p['accessToken']) for p in players]
  if all(c['state']=='finished' for c in connections):
   finished=True
   time.sleep(2)
   evidence={'matchId':match,'mode':room['mode'],'playlist':room['playlist'],'maxPlayers':room['max_players'],'bots':room['bot_fill'],'abilities':room['abilities'],'public':public,'reconnected':reconnected,'participants':[{'playerId':p['playerId'],'place':c['place'],'finished':c['finished'],'wallet':request('GET','/v1/me',p['accessToken'])['bolts']} for p,c in zip(players,connections)],'elapsedSeconds':round(time.monotonic()-started,2)}
   client_paths=[out/('client-0-reconnect.unity.log' if reconnected else 'client-0.unity.log'),out/'client-1.unity.log'][:human_count]
   podiums=[re.findall(r'TC_SMOKE_PODIUM winner=(-?\d+)',path.read_text()) for path in client_paths]
   if not all(podiums) or len({p[-1] for p in podiums})!=1:raise AssertionError('Clients did not agree on podium winner')
   evidence['winnerSlot']=int(podiums[0][-1])
   evidence['clientRounds']=[re.findall(r'TC_SMOKE_ROUND[^\n]+',path.read_text()) for path in client_paths]
   if os.environ.get('TC_SMOKE_CHECK_MAP_LIMITS')=='1':
    limits=[32,24,32,12,16,16,24,12,8,12,16]
    fields=[]
    for lines in evidence['clientRounds']:
     rounds=[tuple(map(int,re.search(r'TC_SMOKE_ROUND (\d+) slot=-?\d+ map=(\d+) couriers=(\d+) qualifiers=(\d+)',line).groups())) for line in lines]
     if len(rounds)!=len(room['playlist']):raise AssertionError('Client did not observe the complete route')
     for index,(number,course,count,qualifiers) in enumerate(rounds):
      if number!=index+1 or course!=room['playlist'][index] or count>limits[course]:raise AssertionError('Round exceeded its map capacity')
      if index and count>rounds[index-1][3]:raise AssertionError('More players advanced than qualified')
     fields.append(rounds)
    if any(field!=fields[0] for field in fields):raise AssertionError('Clients disagreed on map populations')
    evidence['roundFields']=fields[0]
   private_json(out/'result.json',evidence);print(json.dumps(evidence),flush=True)
   if public and any(not c['awarded'] or p['wallet']!=c['reward_bolts'] for p,c in zip(evidence['participants'],connections)):raise AssertionError('Public receipt and persisted reward disagree')
   if not public and not bot_fill and not any(c['finished'] for c in connections):raise AssertionError('No courier physically completed the course')
   if not public and bot_fill and evidence['winnerSlot']<0:raise AssertionError('The crowded match did not resolve a winner')
   if not public and any(request('GET','/v1/me',p['accessToken'])['bolts']!=0 for p in players):raise AssertionError('Private race awarded currency')
   break
  time.sleep(1)
 if not finished:raise TimeoutError('Match did not settle')
finally:
 for child in children:
  if child.poll() is None:child.terminate()
 for child in children:
  try:child.wait(timeout=10)
  except subprocess.TimeoutExpired:child.kill();child.wait()
 for log in logs:log.close()
 if finished:
  for p in players:request('DELETE','/v1/parties/'+room['id']+'/membership',p['accessToken'])
