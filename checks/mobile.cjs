const {chromium}=require('playwright'), {pathToFileURL}=require('url'), path=require('path'), assert=require('node:assert');
(async()=>{
const browser=await chromium.launch({executablePath:process.env.PAW_BROWSER || undefined,headless:true});
try{
for(const [width,height] of [[390,844],[320,568],[412,732]]){
 const page=await browser.newPage({viewport:{width,height},hasTouch:true,isMobile:true});
 let errs=[];page.on('pageerror',e=>errs.push(e.message));page.on('console',m=>{if(m.type()==='error')errs.push(m.text().slice(0,100))});
 await page.clock.install({time:new Date('2026-12-30T13:00:00')});
 await page.goto(pathToFileURL(process.env.PAW_MOBILE || path.resolve(__dirname,'portable','FlaskPaw.html')).href);await page.waitForTimeout(350);
 await page.locator('[data-pose="5"]').tap();await page.waitForTimeout(380);
 await page.screenshot({path:path.join(__dirname,'portable','phone'+width+'.png')});
 let info=await page.evaluate(()=>[document.documentElement.scrollWidth,document.documentElement.scrollHeight,ctx.getImageData(0,0,320,320).data.filter((a,i)=>i%4===3&&a>0).length,images.length]);
 console.log(width,info,errs);assert(!errs.length&&info[0]<=width&&info[1]<=height+1&&info[2]>12000&&info[3]===240);
 for(const id of [9,6,7]){await page.locator('[data-pose="'+id+'"]').tap();assert.equal(await page.evaluate(()=>pose),id)}
 await page.locator('#less').tap();await page.locator('#go').tap();await page.clock.fastForward(5500);
 await page.locator('#go').tap();let paused=await page.locator('#remaining').innerText();assert.match(paused,/19:5/);
 await page.reload();assert.equal(await page.locator('#remaining').innerText(),paused);
 await page.locator('#go').tap();await page.clock.fastForward(1200000);
 assert.equal(await page.locator('#remaining').innerText(),'00:00');assert.equal(await page.evaluate(()=>pose),3);
 await page.locator('#reset').tap();assert.equal(await page.locator('#remaining').innerText(),'20:00');
 assert.equal(errs.length,0);await page.close();console.log('ok',width)
}
}finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
