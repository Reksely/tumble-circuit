import { spawn, type ChildProcess } from 'node:child_process';
import { mkdir, open } from 'node:fs/promises';
import { resolve } from 'node:path';

// Local/deployment worker: each Unity process owns one match and claims its allocation.
// API and server credentials stay in the child environment, never client artifacts or argv.
const api = new URL(process.env.TC_API_URL ?? 'http://127.0.0.1:59435');
if (api.protocol !== 'https:' && !(api.protocol === 'http:' && ['127.0.0.1','localhost','[::1]'].includes(api.hostname))) throw new Error('HTTPS required');
const serverKey=process.env.TC_SERVER_KEY, binary=process.env.TC_SERVER_BINARY;
if (!serverKey || serverKey.length<32 || !binary) throw new Error('TC_SERVER_KEY and TC_SERVER_BINARY are required');
const capacity=Number(process.env.TC_SERVER_CAPACITY ?? 2), firstPort=Number(process.env.TC_SERVER_FIRST_PORT ?? 57770);
if (!Number.isInteger(capacity)||capacity<1||capacity>8||!Number.isInteger(firstPort)||firstPort<1024||firstPort+capacity>65535) throw new Error('Invalid worker capacity or ports');
const logs=resolve(process.env.TC_SERVER_LOG_DIR ?? '../Verification/servers');await mkdir(logs,{recursive:true});
const children=new Map<number,ChildProcess>(), attempted=new Set<string>();let stopping=false;
async function poll() {
  const response=await fetch(new URL('/internal/allocations',api),{headers:{authorization:'Bearer '+serverKey},signal:AbortSignal.timeout(8000)});
  if(!response.ok)throw new Error('Allocation request status '+response.status);
  const payload=await response.json() as { matches: {id:string}[] };
  for(const match of payload.matches) {
    if(stopping||children.size>=capacity)break;
    if(!/^[0-9a-f-]{36}$/.test(match.id)||attempted.has(match.id))continue;
    let port=firstPort;while(children.has(port))port++;
    attempted.add(match.id);
    const log=await open(resolve(logs,match.id+'.stdout.log'),'a',0o600);
    const child=spawn(binary!,['-batchmode','-nographics','-logFile',resolve(logs,match.id+'.unity.log'),'-job-worker-count','2'],{
      env:{...process.env,TC_SERVER_MATCH:match.id,TC_SERVER_PORT:String(port),TC_SERVER_BIND:process.env.TC_SERVER_BIND??'127.0.0.1',TC_SERVER_HOST:process.env.TC_SERVER_HOST??'127.0.0.1'},
      stdio:['ignore',log.fd,log.fd]
    });
    children.set(port,child);await log.close();
    child.once('error',()=>{children.delete(port);console.error('TC_ALLOCATOR_SPAWN_FAILED',match.id);});
    child.once('exit',code=>{children.delete(port);console.log('TC_ALLOCATOR_EXIT',match.id,code);});
    console.log('TC_ALLOCATOR_SPAWN',match.id,port);
  }
}
for(const signal of ['SIGINT','SIGTERM'] as const)process.on(signal,()=>{stopping=true;for(const child of children.values())child.kill('SIGTERM');});
while(!stopping){try{await poll();}catch(error){console.error(error instanceof Error?error.message:'Allocation failed');}await new Promise(resolve=>setTimeout(resolve,2000));}
