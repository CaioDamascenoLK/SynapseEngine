// node test.cjs
const fs=require('node:fs'),path=require('node:path'),os=require('node:os'),cp=require('node:child_process')
const tmp=fs.mkdtempSync(path.join(os.tmpdir(),'synapse-test-'))
const file=path.join(tmp,'test.html')
const edge=process.env.BROWSER_EXE||'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'
const tests=fs.readFileSync('smoke.js','utf8')
fs.writeFileSync(file,fs.readFileSync('index.html','utf8').replace('</script></html>',()=>'</script><script>'+tests+'</script></html>'))
const dom=cp.execFileSync(edge,['--headless','--disable-gpu','--no-first-run','--user-data-dir='+path.join(tmp,'profile'),'--virtual-time-budget=5000','--dump-dom',require('node:url').pathToFileURL(file).href],{encoding:'utf8',timeout:30000,maxBuffer:4000000})
if(!dom.includes('<title>PASS</title>'))throw Error(dom.match(/<title>([^<]+)/)?.[1]||'Smoke failed')
const bytes=Buffer.from(dom.match(/<body>([A-Za-z0-9+/=]+)/)[1],'base64')
if(bytes.toString('ascii',0,2)!=='MZ'||!bytes.subarray(-4-bytes.readUInt32LE(bytes.length-4),-4).toString().startsWith('<!doctype'))throw Error('Invalid package')
console.log('PASS')
fs.rmSync(tmp,{recursive:true,force:true,maxRetries:5,retryDelay:250})
