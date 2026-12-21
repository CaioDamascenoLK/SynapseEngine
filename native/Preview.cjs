// Launch EZhost with a loopback listener. Only send pathnames (no query values) to Studio.
const fs = require('fs')
const path = require('path')
const {createStaticServer} = require('./host.cjs')
const dir = path.resolve(process.argv[2])
if(!fs.statSync(path.join(dir,'index.html')).isFile()) throw Error('Falta index.html')
const server = createStaticServer(dir)
server.on('request', (req,res) => {
  const socket = req.socket, previous = socket.bytesWritten
  const name = encodeURI(req.url.split('?')[0].slice(0,260))
  res.once('finish',()=>console.log(['REQUEST',res.statusCode,req.method,name,Math.max(0,socket.bytesWritten-previous)].join('\t')))
})
server.on('error',e=>{console.error(e.code==='EADDRINUSE'?'Porta 8788 ocupada.':e.message);process.exitCode=1})
server.listen(8788,'127.0.0.1',()=>console.log('READY'))
