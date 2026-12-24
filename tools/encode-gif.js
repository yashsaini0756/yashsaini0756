const fs = require('fs');
const path = require('path');
const dir = process.argv[2], output = process.argv[3];
if (!dir || !output) throw Error('Usage: node encode-gif.js frames output.gif');
const files = fs.readdirSync(dir).filter(f=>f.endsWith('.bmp')).sort();
function read(file) {
 const b=fs.readFileSync(path.join(dir,file)), w=b.readInt32LE(18), h=b.readInt32LE(22), off=b.readUInt32LE(10), stride=(w*3+3)&~3;
 if(b.readUInt16LE(28)!==24 || h<0) throw Error('Expected bottom-up 24-bit BMP');
 const pixels=new Uint16Array(w*h);
 for(let y=0;y<h;y++)for(let x=0;x<w;x++){
  let i=off+(h-1-y)*stride+x*3;
  pixels[y*w+x]=((b[i+2]>>3)<<10)|((b[i+1]>>3)<<5)|(b[i]>>3);
 }
 return {w,h,pixels};
}
const hist=new Uint32Array(32768);
for(const f of files){const {pixels}=read(f);for(let i=0;i<pixels.length;i+=3)hist[pixels[i]]++;}
let boxes=[Array.from(hist.keys()).filter(i=>hist[i])];
const component=(v,c)=>(v>>(10-c*5))&31;
function stats(box){
 let lo=[31,31,31],hi=[0,0,0],n=0;
 for(const v of box){n+=hist[v];for(let c=0;c<3;c++){let x=component(v,c);lo[c]=Math.min(lo[c],x);hi[c]=Math.max(hi[c],x);}}
 let ranges=hi.map((x,c)=>x-lo[c]);let axis=ranges.indexOf(Math.max(...ranges));
 return {axis,score:box.length>1?(ranges[axis]+1)*Math.sqrt(n):0,n};
}
while(boxes.length<256){
 let scores=boxes.map(stats),i=scores.reduce((best,s,j)=>s.score>scores[best].score?j:best,0);
 if(!scores[i].score)break;
 let box=boxes[i],{axis,n}=scores[i];box.sort((a,b)=>component(a,axis)-component(b,axis));
 let sum=0,cut=1;for(let k=0;k<box.length-1;k++){sum+=hist[box[k]];cut=k+1;if(sum>=n/2)break;}
 boxes.splice(i,1,box.slice(0,cut),box.slice(cut));
}
let palette=boxes.map(box=>{
 let n=0,s=[0,0,0];for(const v of box){n+=hist[v];for(let c=0;c<3;c++)s[c]+=component(v,c)*hist[v];}
 return s.map(x=>Math.min(255,Math.round(x/n*255/31)));
});
while(palette.length<256)palette.push([0,0,0]);
let lut=new Uint8Array(32768);
for(let v=0;v<32768;v++){
 let rgb=[component(v,0)*255/31,component(v,1)*255/31,component(v,2)*255/31],best=0,d=Infinity;
 for(let j=0;j<palette.length;j++){let p=palette[j],q=(rgb[0]-p[0])**2+(rgb[1]-p[1])**2+(rgb[2]-p[2])**2;if(q<d){d=q;best=j;}}
 lut[v]=best;
}
function lzw(data){
 let out=[],acc=0,bits=0;
 function emit(code){acc|=code<<bits;bits+=9;while(bits>=8){out.push(acc&255);acc>>>=8;bits-=8;}}
 let dict=new Map(),next=258,prefix=data[0];emit(256);
 for(let i=1;i<data.length;i++){
  let k=data[i],key=prefix*256+k,found=dict.get(key);
  if(found!==undefined){prefix=found;continue;}
  emit(prefix);
  if(next<508)dict.set(key,next++);
  else {emit(256);dict.clear();next=258;}
  prefix=k;
 }
 emit(prefix);emit(257);if(bits)out.push(acc&255);return Buffer.from(out);
}
let first=read(files[0]),chunks=[];
const push=b=>chunks.push(Buffer.from(b)), u16=n=>[n&255,n>>8&255];
push(Buffer.from('GIF89a'));push([...u16(first.w),...u16(first.h),0xf7,0,0]);push(palette.flat());
push([0x21,0xff,0x0b]);push(Buffer.from('NETSCAPE2.0'));push([3,1,0,0,0]);
for(const f of files){
 const {w,h,pixels}=read(f);if(w!==first.w||h!==first.h)throw Error('Frame dimensions differ');
 push([0x21,0xf9,4,4,...u16(8),0,0]);
 push([0x2c,0,0,0,0,...u16(w),...u16(h),0,8]);
 let indexed=new Uint8Array(pixels.length);for(let i=0;i<pixels.length;i++)indexed[i]=lut[pixels[i]];
 let compressed=lzw(indexed);
 for(let i=0;i<compressed.length;i+=255){let b=compressed.subarray(i,i+255);push([b.length]);push(b);}
 push([0]);
}
push([0x3b]);fs.writeFileSync(output,Buffer.concat(chunks));console.log(output,fs.statSync(output).size,'bytes',files.length,'frames');
