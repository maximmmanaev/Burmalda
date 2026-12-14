// Run against the built game on the official local SDK dev proxy.
// Requires Playwright; CHROMIUM_PATH can point to an existing Chromium binary.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { chromium, devices } = require('playwright');

async function run() {
  const out = fs.mkdtempSync(path.join(process.env.QA_OUTPUT || require('node:os').tmpdir(), 'portrait-'));
  console.log(out);
  const browser = await chromium.launch({ executablePath: process.env.CHROMIUM_PATH, args: ['--enable-unsafe-swiftshader'] });
  try {
    for (const mobile of [false, true]) {
      const name = mobile ? 'mobile' : 'desktop';
      const viewport = mobile ? {width:390,height:844} : {width:844,height:390};
      const context = await browser.newContext({ ...(mobile ? devices['Pixel 7'] : {}), viewport, ignoreHTTPSErrors:true });
      const page = await context.newPage();
      const log = value => fs.appendFileSync(path.join(out, name + '.jsonl'), JSON.stringify(value) + '\n');
      page.on('console', m => log({kind:m.type(), text:m.text()}));
      page.on('requestfailed', r => log({failed:r.url(), error:r.failure()}));
      page.on('pageerror', e => log({exception:e.message}));
      const ready = page.waitForEvent('console', {predicate:m=>m.text().includes('LoadingAPI.ready()'), timeout:60000});
      await Promise.all([ready,page.goto(process.env.QA_URL || 'https://localhost:18770/',{waitUntil:'domcontentloaded'})]);
      const canvas = page.locator('#unity-canvas');
      const shot = phase => page.screenshot({path:path.join(out,name+'-'+phase+'.png')});
      async function geometry() {
        await page.waitForTimeout(450);
        const data = await canvas.evaluate(c=>{
          const r=c.getBoundingClientRect();
          return {x:r.x,y:r.y,w:r.width,h:r.height,bw:c.width,bh:c.height,vw:innerWidth,vh:innerHeight,dpr:devicePixelRatio};
        });
        log(data);
        assert.ok(Math.abs(data.w-Math.min(data.vw,data.vh*9/16))<1,JSON.stringify(data));
        assert.ok(Math.abs(data.x*2+data.w-data.vw)<1 && Math.abs(data.h-data.vh)<1);
        assert.ok(Math.abs(data.bw/data.bh-data.w/data.h)<0.006);
        return data;
      }
      await shot('start');
      const box=await geometry();
      async function tap(x,y) {
        if(mobile) await page.touchscreen.tap(x,y);
        else await page.mouse.click(x,y,{delay:130});
        await page.waitForTimeout(550);
      }
      await tap(box.x+box.w/2, box.h*.95);
      await shot('confirmed');
      for(const y of [.54,.49,.42,.46]) await tap(box.x+box.w/2,box.h*y);
      await shot('moved');
      await page.setViewportSize({width:viewport.height,height:viewport.width});
      await geometry();
      await shot('resized');
      await context.close();
    }
  } finally { await browser.close(); }
}
run().catch(e=>{console.error(e);process.exitCode=1});
