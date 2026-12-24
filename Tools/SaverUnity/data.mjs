// Unity stores its data archive with LZ4 inside, which hides repetition from Brotli.
// This rewrites the same serialized files into an uncompressed UnityFS container and
// leaves every contained byte unchanged.
function lz4(input,size){
  const out=Buffer.alloc(size)
  let i=0,o=0
  const extend=n=>{
    if(n<15)return n
    for(;;){const x=input[i++];n+=x;if(x!==255)return n}
  }
  while(i<input.length){
    const token=input[i++],literals=extend(token>>4)
    input.copy(out,o,i,i+literals);i+=literals;o+=literals
    if(i>=input.length)break
    const distance=input.readUInt16LE(i);i+=2
    const end=o+extend(token&15)+4
    for(;o<end;o++)out[o]=out[o-distance]
  }
  if(o!==size)throw Error('LZ4 length')
  return out
}
const align=n=>Math.ceil(n/16)*16
function unpack(block,size,flags){
  const kind=flags&63
  if(kind===0)return block
  if(kind===2||kind===3)return lz4(block,size)
  throw Error('UnityFS compression '+kind)
}
export function readArchive(file){
  let at=0
  const text=()=>{const end=file.indexOf(0,at),s=file.toString('latin1',at,end);at=end+1;return s}
  if(text()!=='UnityFS')throw Error('UnityFS')
  const version=file.readUInt32BE(at);at+=4
  const strings=[text(),text()]
  at+=8
  const [packed,plain,flags]=[0,4,8].map(o=>file.readUInt32BE(at+o));at+=12
  if(flags&128)throw Error('UnityFS layout')
  at=align(at)
  const info=unpack(file.subarray(at,at+packed),plain,flags);at+=packed
  if(flags&512)at=align(at)
  const count=info.readUInt32BE(16),parts=[]
  for(let i=0;i<count;i++){
    const row=20+i*10,size=info.readUInt32BE(row),stored=info.readUInt32BE(row+4),kind=info.readUInt16BE(row+8)
    parts.push(unpack(file.subarray(at,at+stored),size,kind));at+=stored
  }
  return {version,strings,flags,info,count,content:Buffer.concat(parts)}
}
export function plainArchive(file){
  const {version,strings,flags,info,count,content}=readArchive(file)
  const directory=Buffer.from(info)
  for(let i=0;i<count;i++){
    const row=20+i*10
    directory.writeUInt32BE(directory.readUInt32BE(row),row+4)
    directory.writeUInt16BE(directory.readUInt16BE(row+8)&~63,row+8)
  }
  const name=Buffer.from('UnityFS\0','latin1'),number=Buffer.alloc(4),sizes=Buffer.alloc(20)
  number.writeUInt32BE(version)
  const head=Buffer.concat([name,number,Buffer.from(strings.join('\0')+'\0','latin1')])
  const first=align(head.length+20)
  let start=first+directory.length
  if(flags&512)start=align(start)
  sizes.writeBigUInt64BE(BigInt(start+content.length))
  sizes.writeUInt32BE(directory.length,8);sizes.writeUInt32BE(directory.length,12);sizes.writeUInt32BE(flags&~63,16)
  const out=Buffer.alloc(start+content.length)
  head.copy(out);sizes.copy(out,head.length);directory.copy(out,first);content.copy(out,start)
  if(!readArchive(out).content.equals(content))throw Error('Archive content changed')
  return out
}
export function webData(file){
  // UnityWebData1.0: a little-endian directory followed by files.
  const start=file.indexOf(0)+1,end=file.readUInt32LE(start),entries=[]
  for(let at=start+4;at<end;){
    const [offset,size,length]=[0,4,8].map(o=>file.readUInt32LE(at+o));at+=12
    entries.push({name:file.toString('utf8',at,at+length),bytes:file.subarray(offset,offset+size)});at+=length
  }
  return {magic:file.subarray(0,start),entries}
}
export function packData(file){
  const {magic,entries}=webData(file)
  for(const e of entries)if(e.name==='data.unity3d')e.bytes=plainArchive(e.bytes)
  const directory=entries.reduce((n,e)=>n+12+Buffer.byteLength(e.name),magic.length+4)
  let offset=directory
  const head=[magic,Buffer.alloc(4)];head[1].writeUInt32LE(directory)
  for(const e of entries){
    const row=Buffer.alloc(12);row.writeUInt32LE(offset);row.writeUInt32LE(e.bytes.length,4);row.writeUInt32LE(Buffer.byteLength(e.name),8)
    head.push(row,Buffer.from(e.name));offset+=e.bytes.length
  }
  return Buffer.concat([...head,...entries.map(e=>e.bytes)])
}
