const assert = require('node:assert/strict');
const fs = require('node:fs');
const http = require('node:http');
const path = require('node:path');
const { chromium } = require('playwright');

async function run() {
  const root = path.resolve('Builds/CrazyGames');
  const out = fs.mkdtempSync(path.join(process.env.QA_OUTPUT || require('node:os').tmpdir(), 'browser-'));
  console.log(out);
  const server = http.createServer((req, res) => {
    const pathname = new URL(req.url, 'http://localhost').pathname;
    if (pathname === '/') {
      res.setHeader('Content-Type','text/html');
      return res.end('<meta name="viewport" content="width=device-width,initial-scale=1"><style>*{margin:0;border:0}iframe{display:block;width:100vw;height:100dvh}</style><iframe src="/game/index.html"></iframe>');
    }
    const file = path.resolve(root,'.'+pathname.replace(/^\/game/,''));
    if (!file.startsWith(root+path.sep) || !fs.existsSync(file) || !fs.statSync(file).isFile()) {
      res.writeHead(404); return res.end();
    }
    res.setHeader('Content-Type',({'.html':'text/html','.js':'application/javascript'})[path.extname(file)] || 'application/octet-stream');
    res.setHeader('Content-Length',fs.statSync(file).size);
    fs.createReadStream(file).pipe(res);
  });
  await new Promise(resolve => server.listen(0,'127.0.0.1',resolve));
  let browser;
  try {
    const args = process.env.QA_METAL === '1'
      ? ['--use-gl=angle','--use-angle=metal']
      : ['--enable-unsafe-swiftshader'];
    browser = await chromium.launch({ executablePath:process.env.CHROMIUM_PATH,args });
    for (const [width,height,mobile] of [[390,844,true],[430,932,true],[844,390,false],[907,510,false],[1216,684,false],[800,450,true]]) {
      const name = width+'x'+height;
      const context = await browser.newContext({viewport:{width,height},hasTouch:mobile,isMobile:mobile});
      const page = await context.newPage();
      await page.addInitScript(()=>{
        // Meter only the sound check. Do not rely on the existence of an AudioClip.
        const connect=AudioNode.prototype.connect;
        window.checkPeak=0;
        AudioNode.prototype.connect=function(node,...args){
          if (node===this.context.destination && this instanceof GainNode) {
            const meter=this.context.createAnalyser();
            connect.call(this,meter);
            const samples=new Float32Array(meter.fftSize);
            const timer=setInterval(()=>{
              meter.getFloatTimeDomainData(samples);
              for(const x of samples) window.checkPeak=Math.max(window.checkPeak,Math.abs(x));
            },20);
            setTimeout(()=>clearInterval(timer),450);
          }
          return connect.call(this,node,...args);
        };
        document.addEventListener('load',event=>{
          if(event.target.tagName!=='SCRIPT' || !event.target.src.includes('.loader.js')) return;
          const create=window.createUnityInstance;
          window.createUnityInstance=(...args)=>{
            performance.mark('unity-start');
            return create(...args).then(instance=>{
              performance.mark('unity-initialized');
              return instance;
            });
          };
        },true);
      });
      const messages=[], failures=[], requests=[];
      page.on('console',m=>messages.push(m.text()));
      page.on('pageerror',e=>failures.push(e.message));
      page.on('response',r=>{if(r.status()>=400) failures.push(r.status()+' '+r.url());});
      page.on('requestfailed',r=>failures.push(r.url()));
      page.on('request',r=>requests.push(r.url()));
      try {
        const ready = page.waitForEvent('console',{
          predicate:m=>/\[Save\] Progress restored|does not support WebGL/i.test(m.text()),timeout:90000
        }).then(m=>assert.ok(m.text().includes('[Save] Progress restored'),m.text()));
        await Promise.all([ready,page.goto('http://127.0.0.1:'+server.address().port)]);
        const frame=page.frames().find(f=>f.url().includes('/game/index.html'));
        const timings=await frame.evaluate(async()=>{
          await new Promise(done=>requestAnimationFrame(()=>requestAnimationFrame(done)));
          const resources=[...performance.getEntriesByType('navigation'),...performance.getEntriesByType('resource')];
          return {saveReadyFrameMs:performance.now(),unityMarks:performance.getEntriesByType('mark').map(m=>({name:m.name,ms:m.startTime})),resources:resources.map(r=>({name:r.name,encoded:r.encodedBodySize,transfer:r.transferSize}))};
        });
        async function geometry() {
          const box=await frame.locator('canvas').boundingBox();
          const view=page.viewportSize();
          assert.ok(Math.abs(box.width-Math.min(view.width,view.height*9/16))<1);
          assert.ok(Math.abs(box.height-view.height)<1);
          assert.ok(Math.abs(box.x*2+box.width-view.width)<1);
          return box;
        }
        const box=await geometry();
        const shot=phase=>page.screenshot({path:path.join(out,name+'-'+phase+'.png')});
        await page.waitForTimeout(1200);
        await shot('camp');
        async function tap(y, column=.5) {
          const x=box.x+box.width*column, top=box.y+box.height*y;
          if(mobile) await page.touchscreen.tap(x,top);
          else await page.mouse.click(x,top,{delay:110});
          await page.waitForTimeout(550);
        }
        await tap(.954);
        timings.soundPeak=await frame.evaluate(()=>window.checkPeak);
        assert.ok(timings.soundPeak>.01, 'Silent camp sound check: '+name);
        const record = width === 390;
        if (record) await frame.evaluate(()=>{
          const canvas=document.querySelector('canvas');
          const stream=canvas.captureStream(24);
          const recorder=new MediaRecorder(stream,{mimeType:'video/webm;codecs=vp8'});
          const chunks=[];
          recorder.ondataavailable=e=>chunks.push(e.data);
          window.finishRecording=()=>new Promise(resolve=>{
            recorder.onstop=async()=>{
              const reader=new FileReader();
              reader.onload=()=>resolve(reader.result.split(',')[1]);
              reader.readAsDataURL(new Blob(chunks));
              stream.getTracks().forEach(t=>t.stop());
            };
            recorder.stop();
          });
          recorder.start();
        });
        // Exercise both camp controls with touch and mouse, without tapping the player.
        const useDoor = [390,907,844].includes(width);
        timings.entrance = useDoor ? 'door' : 'play';
        await tap(useDoor ? .39 : .86);
        await shot('start');
        timings.afterEntranceMs = await frame.evaluate(()=>performance.now());
        const aspect=box.width/box.height;

        await page.waitForTimeout(900);
        await shot('steady');
        // Anchored at the top right of a 1080 × 1920 expanding canvas.
        await tap(236 * Math.min(aspect / 1080, 1 / 1920), .917);
        await shot('paused');
        await tap(.5);
        await shot('resumed');
        if (record) {
          const session = await context.newCDPSession(page);
          async function touch(type, y) {
            const point = {x:box.x+box.width*.5,y:box.y+box.height*y};
            await session.send('Input.dispatchTouchEvent',{type,touchPoints:type==='touchEnd'?[]:[point]});
            await page.waitForTimeout(300);
          }
          await touch('touchStart',.66);
          await touch('touchMove',.66-.14*aspect);
          await shot('right');
          await touch('touchMove',.66);
          await touch('touchEnd',.66);
          await shot('cancel');
          await tap(.66-.14*aspect);
          await page.waitForTimeout(500);
          await touch('touchStart',.66-.14*aspect);
          await shot('left');
          await touch('touchEnd',.66-.14*aspect);
          await tap(.53);
          await tap(.58);
          await session.detach();
        } else {
          for(const y of [.66-.14*aspect,.57,.53,.58]) await tap(y);
        }
        await shot('moved');
        if(record) {
          const end=Date.now()+13000;
          while(Date.now()<end) {
            for(const y of [.58,.54,.51]) await tap(y);
            // Exercise the roll and restart hit areas when a run ends.
            await tap(.5+.425*aspect,.284);
            await page.waitForTimeout(600);
            await tap(.75);
          }
          const video=await frame.evaluate(()=>window.finishRecording());
          fs.writeFileSync(path.join(out,'gameplay.webm'),Buffer.from(video,'base64'));
        }
        await page.setViewportSize({width:height,height:width});
        await page.waitForTimeout(500);
        await geometry();
        await shot('resized');
        assert.ok(requests.every(u=>!u.endsWith('/sdk.js')));
        assert.deepEqual(failures,[]);
        fs.writeFileSync(path.join(out,name+'-timings.json'),JSON.stringify(timings,null,2));
      } finally {
        fs.writeFileSync(path.join(out,name+'-console.json'),JSON.stringify({messages,failures,requests},null,2));
        await context.close();
      }
    }
  } finally {server.close();await browser?.close();}
}
run().catch(e=>{console.error(e);process.exitCode=1;});
