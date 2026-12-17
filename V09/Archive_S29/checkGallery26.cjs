const { chromium }=require('playwright')
;(async()=>{
 const browser=await chromium.launch({channel:'chrome',headless:true})
 try {
  const p=await browser.newPage({viewport:{width:1280,height:850}})
  p.on('pageerror',err=>console.error(err))
  await p.goto(require('url').pathToFileURL(process.cwd()+'/S26验收对照.html').href)
  for(let i=0;i<3;i++){
    await p.locator('nav button').nth(i).click()
    const size=await p.locator('main img').evaluateAll(async imgs=>Promise.all(imgs.map(async img=>{await img.decode();return img.naturalWidth})))
    if(size.length!==[20,7,23][i]||!size.every(v=>v===1280))throw Error('wrong image')
    console.log(i,size.length)
    if(i===0){
      for(let j=0;j<10;j++)await p.locator('section').nth(j).screenshot({path:'Output/compare26-'+j+'.png'})
      await p.locator('main img').first().click()
      console.log(await p.locator('dialog span').innerText())
      await p.keyboard.press('Space')
      console.log(await p.locator('dialog span').innerText())
      await p.keyboard.press('ArrowRight');await p.keyboard.press('Escape')
    }
  }
 }finally{await browser.close()}
})()
