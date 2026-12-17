const out=process.argv[2];require("fs").mkdirSync(out,{recursive:true});
const sharp=require("sharp");
let tails=Array.from({length:7},(_,i)=>'<g transform="rotate('+i*360/7+' 55 64)"><path fill="#ffa91d" stroke="#602e16" stroke-width="1.8" d="M54 64Q19 23 67 9Q53 19 67 28L61 28Q74 47 54 64"/><path fill="#fff3b5" d="M54 62Q32 23 67 9Q44 24 54 62"/></g>').join('');
sharp(Buffer.from(`<svg width="512" height="512" viewBox="0 0 128 128" xmlns="http://www.w3.org/2000/svg">${tails}<path d="M64 63L100 49Q122 42 126 60Q126 73 104 77Z" fill="#ffb923" stroke="#602e16" stroke-width="3"/><path d="M102 52Q121 46 123 60Q122 71 104 72C86 72 87 58 102 52" fill="#fff7d7"/></svg>`)).resize(128).png({adaptiveFiltering:true}).toFile(out+"/Whorl.png");
