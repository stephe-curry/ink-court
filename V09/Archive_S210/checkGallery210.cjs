const {chromium}=require('playwright'),assert=require('node:assert/strict');
(async()=>{
 const browser=await chromium.launch({channel:'chrome',headless:true})
 try{
 const p=await browser.newPage({viewport:{width:1360,height:840}})
 const errors=[];p.on('pageerror',e=>errors.push(e.message))
 await p.goto(require('url').pathToFileURL(process.cwd()+'/S210验收对照.html').href)
 const imgs=p.locator('figure img')
 assert.equal(await imgs.count(),45)
 const verify=async()=>assert(await imgs.evaluateAll(async a=>{await Promise.all(a.map(i=>i.decode()));return a.every(i=>i.naturalWidth===1280&&i.naturalHeight===720)}))
 await verify()
 await p.locator('#zoom').click()
 for(const b of await p.locator('aside button:nth-child(2)').all())await b.click()
 await verify()
 await imgs.nth(5).click()
 assert(await p.locator('dialog').isVisible())
 await p.keyboard.press('Escape')
 await p.setViewportSize({width:390,height:844})
 assert(await p.evaluate(()=>document.documentElement.scrollWidth<=innerWidth))
 assert.equal(await p.locator('video').evaluate(v=>v.duration),15)
 assert.deepEqual(errors,[])
 console.log('PASS 45 frames, five alternate stages, zoom, viewer, phone width, 15s media')
 }finally{await browser.close()}
})()
