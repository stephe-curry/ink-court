const {chromium}=require('playwright'), assert=require('node:assert/strict');
(async()=>{
  const browser=await chromium.launch({channel:'chrome',headless:true});
  try{
    const page=await browser.newPage({viewport:{width:1360,height:840}});
    const errors=[];
    page.on('pageerror',e=>errors.push(e.message));
    await page.goto(require('url').pathToFileURL(process.cwd()+'/S3a验收对照.html').href);
    const images=page.locator('figure img');
    assert.equal(await images.count(),20);
    assert(await images.evaluateAll(async a=>{
      await Promise.all(a.map(i=>i.decode()));
      return a.every(i=>i.naturalWidth===1280&&i.naturalHeight===720||i.src.endsWith('benchmark.jpg'));
    }));
    const duration=await page.locator('video').evaluate(v=>v.duration);
    assert(Math.abs(duration-19)<.1);
    await images.first().click();
    await page.keyboard.press('ArrowRight');
    assert.match(await page.locator('dialog span').textContent(),/交战/);
    await page.keyboard.press('Escape');
    assert(!(await page.locator('dialog').isVisible()));
    for(const width of [1360,390]){
      await page.setViewportSize({width,height:840});
      assert(await page.evaluate(()=>document.body.scrollWidth<=innerWidth));
    }
    assert.deepEqual(errors,[]);
    console.log('PASS 20 images, video, dialog navigation, desktop & mobile');
  }finally{await browser.close()}
})();
