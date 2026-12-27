// SPDX-License-Identifier: AGPL-3.0-only
// Motif Relay by Cilian. See LICENSE.
'use strict';
const http=require('node:http'), crypto=require('node:crypto');
const key=()=>crypto.randomBytes(16).toString('hex');
const secret=process.env.MOTIF_HOST_KEY || key();
if(!/^[a-f0-9]{32}$/.test(secret))throw Error('Expected a 32 digit lowercase hex host key');
// Only the service secret creates rooms. Index each room separately by listener code and publisher token.
const rooms=new Map(), hosts=new Map(), groups=new Map();
function end(r){
 rooms.delete(r.code);hosts.delete(r.host);
 for(const out of r.listeners)out.end();
}
const server=http.createServer(async(req,res)=>{
 const reply=(status,value='')=>{res.writeHead(status,{'Cache-Control':'no-store'});res.end(value)};
 try{
 const token=req.headers.authorization?.match(/^Bearer ([a-f0-9]{32})$/)?.[1];
 if(!token||req.headers.origin)return reply(403);
 const op=req.method+' '+req.url;
 if(/^POST \/group\/(create|poll|start|leave)$/.test(op)){
 const now=Date.now(),id=req.headers['x-dancer'],length=Number(req.headers['x-length']);
 for(const [code,g] of groups)if(now>=g.expires)groups.delete(code);
 if(!/^[a-f0-9]{32}$/.test(id)||!Number.isSafeInteger(length)||length<1)return reply(400);
 if(op==='POST /group/create'){
 if(token!==secret)return reply(403);
 if(groups.size>=4)return reply(429);
 const count=Number(req.headers['x-count']),delay=Number(req.headers['x-delay']);
 if(!Number.isInteger(count)||count<2||count>10||![3,6,10,15].includes(delay))return reply(400);
 const code=key(),leader=key();
 groups.set(code,{code,leader,id,length,count,delay,expires:now+300000,ready:new Map([[id,now]])});
 return reply(200,code+' '+leader);
 }
 const g=groups.get(token)||[...groups.values()].find(x=>x.leader===token&&x.id===id);
 if(!g)return reply(404);
 const lead=token===g.leader;
 if(!lead&&id===g.id)return reply(403);
 if(length!==g.length)return reply(409);
 const close=()=>groups.delete(g.code);
 for(const [who,last] of g.ready)if(now-last>2000)g.ready.delete(who);
 if(!lead&&!g.ready.has(g.id)||g.start&&g.ready.size!==g.count){close();return reply(404);}
 if(op==='POST /group/leave'){
 if(lead||g.ready.delete(id)&&g.start)close();
 return reply(200);
 }
 if(!g.ready.has(id)&&g.ready.size>=g.count)return reply(409);
 g.ready.set(id,now);
 if(op==='POST /group/start'){
 if(!lead)return reply(403);
 if(g.start||g.ready.size!==g.count)return reply(409);
 g.start=now+g.delay*1000;g.expires=g.start+1000;
 }
 return reply(200,[g.ready.size,g.count,g.start?Math.max(0,g.start-now):-1].join(' '));
 }
 const phase=op==='POST /create-position';
 const sync=phase||op==='POST /create-sync';
 if(sync||op==='POST /create'||op==='POST /create-set'){
 if(token!==secret)return reply(403);
 if(rooms.size>=4)return reply(429);
 const r={phase,sync,set:sync||op==='POST /create-set',code:key(),host:key(),listeners:new Set(),expires:Date.now()+300000,n:0};
 rooms.set(r.code,r);hosts.set(r.host,r);return reply(200,r.code+r.host);
 }
 if(op==='GET /listen'){
 const r=rooms.get(token);if(!r)return reply(404);
 if(r.listeners.size>=10)return reply(429);
// Negotiate per listener. Older clients read fixed lengths, so trim unrequested extensions before writing.
 res.syncFrames=r.sync&&req.headers['x-motif-sync']==='3';
 res.phaseFrames=r.phase&&res.syncFrames&&req.headers['x-motif-position']==='1';
 res.writeHead(200,{'X-Motif-Format':res.phaseFrames?'4':res.syncFrames?'3':r.set?'2':'1','Content-Type':'application/octet-stream','Cache-Control':'no-store, no-transform','X-Accel-Buffering':'no'});
 res.flushHeaders();r.listeners.add(res);res.on('close',()=>r.listeners.delete(res));return;
 }
 const r=hosts.get(token);if(!r)return reply(403);
 if(op==='POST /end'){end(r);return reply(200);}
// Each POST carries one 250 ms frame. Keep lengths and little-endian offsets aligned with AirRoom in Motif.cs.
 const size=r.phase?22082:r.sync?22074:r.set?22062:22054;
 if(op!=='POST /audio'||req.headers['content-length']!==String(size))return reply(400);
 const chunks=[];for await(const c of req)chunks.push(c);
 const frame=Buffer.concat(chunks);
// Reading the body yielded control. Check membership and sequence again in case another request won.
 if(!hosts.has(token)||frame.length!==size||frame.readUInt32LE()!==r.n||r.n>=(r.set?115200:240)||r.set&&(frame.readInt32LE(4)<0||frame.readUInt32LE(8)>7))return reply(409);
 if(r.sync&&(frame.readUInt32LE(22062)>65535||frame.readUInt32LE(22066)>10000||frame.readInt32LE(22070)<0))return reply(409);
 if(r.phase){const p=frame.readUInt32LE(22074),d=frame.readUInt32LE(22078);if(d>3600000||(d?p>=d:p!==0))return reply(409);}
 r.start??=Date.now();if(r.n*250>Date.now()-r.start+1000)return reply(429);
 r.n++;r.expires=Date.now()+5000;
// Disconnect a lagging listener instead of queuing stale audio or delaying the entire room.
 for(const out of r.listeners){if(out.writableLength>size*5)out.destroy();else out.write(r.sync&&!out.syncFrames?frame.subarray(0,22062):r.phase&&!out.phaseFrames?frame.subarray(0,22074):frame);}
 reply(200,String(r.listeners.size));
 }catch{res.destroy();}
});
setInterval(()=>{for(const r of rooms.values())if(Date.now()>r.expires)end(r)},500).unref();
server.maxConnections=64;server.requestTimeout=10000;server.headersTimeout=8000;
server.listen(Number(process.env.MOTIF_PORT||17871),'127.0.0.1',()=>{
 console.log('Motif Live relay on http://127.0.0.1:'+server.address().port);
 if(!process.env.MOTIF_HOST_KEY)console.log('Host key (keep private): '+secret);
});
