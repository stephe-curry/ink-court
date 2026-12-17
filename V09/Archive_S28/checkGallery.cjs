const { chromium }=require('playwright')
;(async()=>{
 const browser=await chromium.launch({channel:'chrome',headless:true})
 try {
  const p=await browser.newPage()
  p.on('pageerror',err=>console.error(err))
  await p.goto(require('url').pathToFileURL(process.cwd()+'/S2验收对照.html').href)
  for(let i=0;i<3;i++){
    await p.locator('nav button').nth(i).click()
    const size=await p.locator('main img').evaluateAll(async imgs=>Promise.all(imgs.map(async img=>{await img.decode();return img.naturalWidth})))
    console.log(size)
    if(size.length!==[10,13,5][i]||!size.every(v=>v===(i===2?960:1280)))throw Error('wrong image')
  }
  await p.locator('main select').first().selectOption({index:1})
  await p.locator('main img').first().click()
  console.log(await p.locator('dialog span').innerText())
  await p.keyboard.press('ArrowRight');await p.keyboard.press('Escape')
  await p.locator('#reveal').click();console.log(await p.locator('main figcaption').first().innerText())
  await p.locator('#mix').click();console.log(await p.locator('main img').first().getAttribute('alt'))
 }finally{await browser.close()}
})()
