// The optional PDF bundle is local and never fetched from a CDN.
if(location.protocol==='http:'||location.protocol==='https:'){
 const script=document.createElement('script')
 script.src='modules/labels.bundle.js'
 document.head.append(script)
}