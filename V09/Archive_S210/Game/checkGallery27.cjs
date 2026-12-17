const {chromium}=require("playwright")
const assert=require("node:assert/strict")
;(async()=>{
 const browser=await chromium.launch({channel:"chrome",headless:true})
 try {
  const page=await browser.newPage({viewport:{width:1280,height:800}})
  page.on("pageerror",e=>{throw e})
  await page.goto(require('url').pathToFileURL(process.cwd()+'/S27验收对照.html').href)
  await page.locator('video').evaluate(async v=>{v.muted=true;await v.play()})
  await page.waitForFunction(()=>document.querySelector('video').currentTime>.2)
  console.log(await page.locator('video').evaluate(v=>[v.duration,v.videoWidth,v.videoHeight]))
  for(let j=1;j<=3;j++){
   await page.locator('nav button').nth(j).click()
   const images=page.locator('article:visible img')
   assert.equal(await images.count(),[0,12,4,24][j])
   await images.evaluateAll(imgs=>Promise.all(imgs.map(async i=>{await i.decode();if(i.naturalWidth!=1280||i.naturalHeight!=720)throw Error(i.alt)})))
   await images.first().click()
   await page.keyboard.press('ArrowRight')
   assert.equal(await page.locator('dialog span').textContent(),await page.locator('article:visible figcaption').nth(1).textContent())
   await page.keyboard.press('Escape')
   console.log("gallery",j,"PASS")
  }
 }finally{await browser.close()}
})()
