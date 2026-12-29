// node shoot.js <node_modules folder> <folder written by "dotnet run -- export"> <out folder> kind:view[:seedless extra] ...
const [,,mods,data,out,...jobs]=process.argv,fs=require('fs'),path=require('path');const{chromium}=require(require.resolve('playwright',{paths:[mods,path.dirname(process.execPath)+'/../lib/node_modules',process.cwd()]}));
(async()=>{const b=await chromium.launch({args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader','--ignore-gpu-blocklist']});
const w=+process.env.W||960,h=+process.env.H||540,p=await b.newPage({viewport:{width:w,height:h}});
p.on('console',m=>m.type()==='error'&&console.log(m.text().slice(0,600)));p.on('pageerror',e=>console.log('ERR',e.stack.slice(0,500)));
await p.route('http://isle/**',r=>{const u=new URL(r.request().url()).pathname;const f=u.startsWith('/data/')?data+u.slice(5):u.startsWith('/three')?mods+'/three/build'+u:__dirname+'/preview.html';r.fulfill({path:f,contentType:f.endsWith('.js')?'text/javascript':'text/html'})});
for(const j of jobs){const[k,v,a]=j.split(':');await p.goto(`http://isle/?k=${k}&v=${v}&w=${w}&h=${h}${a?'&a='+a:''}`);await p.waitForFunction(()=>document.title==='done',null,{timeout:120000}).catch(()=>console.log('timeout',j));await p.screenshot({path:`${out}/${k}_${v}${a||''}.png`,timeout:120000})}
await b.close()})()
