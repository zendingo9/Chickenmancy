const out=process.argv[2];require("fs").mkdirSync(out,{recursive:true});
const sharp=require("sharp"),fs=require('fs');
sharp(Buffer.from(`<svg width="512" height="512" viewBox="0 0 128 128" xmlns="http://www.w3.org/2000/svg">
<defs><linearGradient id="s" x1=".25" y1="0" x2=".93" y2="1"><stop stop-color="#fffef1"/><stop offset=".67" stop-color="#ffe89e"/><stop offset="1" stop-color="#ef9221"/></linearGradient></defs>
<path d="M7 97Q40 1 97 29Q40 19 7 97M16 108Q60 7 111 52Q61 33 16 108" fill="#ffbf36"/>
<g transform="rotate(-28 75 74)" stroke="#391a06" stroke-width="4" stroke-linejoin="round"><path fill="url(#s)" d="M39 76C39 47 59 20 75 20S111 47 111 76L90 59L79 75L64 56L50 76Z"/><path fill="url(#s)" d="M39 84L52 85L64 68L77 88L90 72L108 85C104 126 46 126 39 84Z"/></g>
<path d="M108 6L111 18L123 21L111 24L108 36L105 24L93 21L105 18Z" fill="#fff9bb"/></svg>`)).resize(128).png({adaptiveFiltering:true}).toFile(out+"/Clutch.png");
