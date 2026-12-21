// node test.cjs
const fs=require('node:fs'),path=require('node:path'),os=require('node:os'),cp=require('node:child_process')
const tmp=fs.mkdtempSync(path.join(os.tmpdir(),'synapse-test-'))
const file=path.join(tmp,'test.html')
const edge=process.env.BROWSER_EXE||'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'
const tests=fs.readFileSync('smoke.js','utf8')
fs.writeFileSync(file,fs.readFileSync('index.html','utf8').replace('</script></html>',()=>'</script><script>'+tests+'</script></html>'))
const dom=cp.execFileSync(edge,['--headless','--disable-gpu','--no-first-run','--user-data-dir='+path.join(tmp,'profile'),'--virtual-time-budget=5000','--dump-dom',require('node:url').pathToFileURL(file).href],{encoding:'utf8',timeout:30000,maxBuffer:4000000})
if(!dom.includes('<title>PASS</title>'))throw Error(dom.match(/<title>([^<]+)/)?.[1]||'Smoke failed')
async function check(){
 const {once}=require('node:events')
 const api=path.join(tmp,'service.cjs')
 fs.writeFileSync(api,decodeURIComponent(dom.match(/<pre id="api-source">([^<]+)/)[1]))
 const proc=cp.spawn(process.execPath,[api],{env:{...process.env,PORT:'0'},windowsHide:true})
 const timeout=setTimeout(()=>proc.kill(),12000)
 try{
   const base=await Promise.race([once(proc.stdout,'data').then(([buf])=>String(buf).trim()),once(proc,'exit').then(()=>{throw Error('API did not start')})])
   const resp=await fetch(base+'/run/3',{method:'POST',headers:{'content-type':'application/json'},body:JSON.stringify({2:'bom dia'})})
   if((await resp.json()).result!=='BOM DIA')throw Error('API output')
 }finally{clearTimeout(timeout);proc.kill()}
 const srv=require('./modules/host.cjs').createStaticServer(path.resolve('dist'))
 srv.listen(0,'127.0.0.1');await once(srv,'listening')
 try{
   const html=await (await fetch('http://127.0.0.1:'+srv.address().port+'/')).text()
   if(!html.includes('studio.js'))throw Error('EZhost')
 }finally{srv.close()}
 console.log('PASS · Studio, HTML, API, EZhost')
}
check().catch(e=>{console.error(e);process.exitCode=1}).finally(()=>fs.rmSync(tmp,{recursive:true,force:true,maxRetries:5,retryDelay:250}))
