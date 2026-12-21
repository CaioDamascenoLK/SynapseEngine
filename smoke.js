async function smoke(){
 const ok=(v,l)=>{if(!v)throw Error(l)}
 const test=async(v,r)=>{
 const frame=document.createElement('iframe')
 document.body.append(frame)
 const d=frame.contentDocument
 d.open();d.write(build(p));d.close()
 const input=d.querySelector('input')
 if(typeof v==='string')input.value=v
 else{const dt=new DataTransfer();dt.items.add(v);input.files=dt.files}
 d.querySelector('button').click()
 await new Promise(resolve=>setTimeout(resolve,100))
 ok(d.querySelector('output').textContent===r,'export '+v+' '+d.querySelector('output').textContent)
 frame.remove()
 }
 await test('25','77 °F')
 $('bars').click()
 await test('001234','001234')
 await test('123','Code128C precisa de número par de dígitos')
 template('hash')
 await test(new File(['abc'],'x'),'ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad')
 template('db');await test('3306','mysql://127.0.0.1:3306/')
 for(const [op,name,key] of [['site','index.php','php'],['bot','bot.py','python']]){
   template(op)
   const f=new File([''],name);Object.defineProperty(f,'webkitRelativePath',{value:'dir/'+name})
   const holder=document.createElement('div')
   runtime(executable(p),holder)
   Object.defineProperty(holder.querySelector('input'),'files',{value:[f]})
   holder.querySelector('button').click()
   await new Promise(resolve=>setTimeout(resolve,30))
   ok(holder.querySelector('output').textContent.includes(key),op)
 }
 template('trim')
 const a=$('flow').querySelector('select');a.value='upper';$('flow').querySelector('button').click()
 await test(' abc ','ABC')
 $('undo').click();await test(' abc ','abc')
 $('redo').click();await test(' abc ','ABC')
 const q=JSON.parse(JSON.stringify(p));ok(validate(q),'schema')
 dirty=false;loadProject(q,3)
 $('plane').querySelector('path').dispatchEvent(new Event('click'));ok(!ready(),'missing')
 const pins=$('plane').querySelectorAll('.node')
 pins[0].querySelector('.right').click();pins[1].querySelector('.left').click()
 ok(ready(),'connect')
 dirty=false;loadProject(example(false),3)
 const data=await pack(build(p)).arrayBuffer()
 let b='';for(const v of new Uint8Array(data))b+=String.fromCharCode(v)
 document.body.textContent=btoa(b);document.title='PASS'
}
window.onerror=m=>document.title='FAIL '+m
smoke().catch(e=>document.title='FAIL '+e.stack)