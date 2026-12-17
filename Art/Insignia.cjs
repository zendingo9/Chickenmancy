// node Insignia.cjs output-directory  (requires sharp)
const sharp=require("sharp"), fs=require("fs"), path=require("path");
const out=process.argv[2];fs.mkdirSync(out,{recursive:true});
const ink="#351805",gold="#f8a626",paper="#fff1b6";
const svg=(w,h,body)=>Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}">${body}</svg>`);
const star='<path d="M0 -16L3 -3L13 0L3 3L0 16L-3 3L-13 0L-3 -3Z"/>';
const hen=`<g stroke="${ink}" stroke-width="4.3" stroke-linejoin="round">
<path fill="${gold}" d="M76 30C65 14 82 11 86 22C90 4 102 12 97 24C110 18 114 28 100 36L94 45L120 49L97 58L88 52Z"/>
<path fill="${paper}" d="M91 63C93 85 68 108 39 91Q17 80 18 70Q1 55 22 57Q7 36 40 51Q48 53 59 51Q70 19 90 30Q101 34 101 45Q89 50 91 63Z"/>
<path fill="${gold}" stroke="none" d="M63 57Q52 60 34 55L47 64L28 64L48 72L40 75Q72 85 74 61Z"/>
<path fill="none" d="M41 90L40 102H50 M65 94L71 102H80"/>
<circle fill="${ink}" stroke="none" cx="87" cy="41" r="4"/></g>`;
const burst=Array.from({length:12},(_,i)=>`<path transform="rotate(${i*30} 64 64)" d="M61 20L64 ${i%2?1:7}L67 20Z"/>`).join('');
const icon=svg(128,128,`<g fill="${gold}">${burst}</g>${hen}<g fill="${paper}" transform="translate(30,26)">${star}</g>`);
const ellipse=(rx,ry)=>`<ellipse rx="${rx}" ry="${ry}"/>`;
const rose=Array.from({length:60},(_,i)=>`<path transform="rotate(${i*6})" d="M0 -174V-${i%5?180:202}"/>`).join('');
const pathArt=svg(506,1003,`<defs><radialGradient id="bg" cy=".34" r=".8"><stop stop-color="#683827"/><stop offset=".58" stop-color="#371e1c"/><stop offset="1" stop-color="#10171e"/></radialGradient></defs>
<rect width="506" height="1003" fill="url(#bg)"/>
<g fill="none" stroke="#d79f56" stroke-width="2" opacity=".45">
<rect x="11" y="11" width="484" height="981"/><rect x="17" y="17" width="472" height="969"/>
<g transform="translate(253 310)">${ellipse(211,211)}${ellipse(206,206)}${rose}${ellipse(163,163)}
<g opacity=".5">${ellipse(135,176)}<g transform="rotate(60)">${ellipse(135,176)}</g><g transform="rotate(-60)">${ellipse(135,176)}</g></g></g>
<path d="M253 522V650M253 36V97M57 567H449M57 577H449"/></g>
<g opacity=".35" transform="translate(61 115) scale(3)">${hen}</g>
<g fill="#ffc461" opacity=".55"><g transform="translate(253 62) scale(1.4)">${star}</g><g transform="translate(253 572)">${star}</g></g>`);
(async()=>{for(const [n,b] of [['Boom',icon],['Yard',pathArt]])await sharp(b,{density:216}).resize(n==='Boom'?128:506).png().toFile(path.join(out,n+'.png'))})();
