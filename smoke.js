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
 $('fresh').click()
 Array.from($('modal').querySelectorAll('.choice')).find(b=>b.textContent.startsWith('Condição')).click()
 await test('8','8 · Aprovado')
 await test('4','4 · Recuperação')
 const prev=current
 template('times')
 const b=p.items[2],n=b.graph[1]
 n.ref=5
 p.items.push({id:5,kind:'field',label:'Segundo valor'})
 $('run').click()
 const inputs=$('stage').querySelectorAll('input')
 inputs[0].value=6;inputs[1].value=7
 $('stage').querySelector('button').click()
 await new Promise(resolve=>setTimeout(resolve,40))
 ok($('stage').querySelector('output').textContent==='42','second field')
 $('design').click()
 n.ref=0;n.key='call';n.arg='triplo'
 p.functions.push({name:'triplo',steps:[{key:'times',arg:'3'}]})
 await test('4','12')
 ok(validate(JSON.parse(JSON.stringify(p))),'roundtrip v2')
 n.next=2;ok(!ready(),'cycle');n.next=3
 $('free').click()
 ok(p.items.every(x=>x.layout)&&$('stage').querySelector('.free'),'free')
 switchTab(prev);await test('5','5 · Recuperação')
 template('sonar');await test('0.6 5 4 3','60.00 m³ · 94.00 m² · α ≈ 0.171')
 template('trim');p.items[0].label='</scr'+'ipt><img src=x onerror=alert(1)>'
 await test(' xyz ','xyz')
 template('upper')
 const source=backend(p)
 const report=document.createElement('pre');report.id='api-source'
 report.textContent=encodeURIComponent(source);document.body.append(report)
 document.title='PASS'
}
window.onerror=m=>document.title='FAIL '+m
smoke().catch(e=>document.title='FAIL '+e.stack)