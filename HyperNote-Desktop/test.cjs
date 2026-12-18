// Run with Node.js, Playwright and Microsoft Edge.
const {chromium} = require('playwright');
const assert = require('node:assert/strict');
const {pathToFileURL} = require('node:url');
const path = require('node:path');
(async()=>{
  const browser = await chromium.launch({channel:'msedge',headless:true});
  try {
    const page = await browser.newPage({viewport:{width:1100,height:850}});
    page.setDefaultTimeout(3000);
    const errors = [];
    page.on('pageerror',e=>errors.push(e.message));
    await page.goto(pathToFileURL(path.join(__dirname,'desktop.html')).href);
    const names = () => page.locator('.row .edit').allTextContents();
    const level = '#fields .priority select';
    await page.click('#changes');
    assert(await page.isVisible('#logDialog'));
    await page.keyboard.press('Escape');
    await page.setInputFiles('#file',{name:'old.json',mimeType:'application/json',
      buffer:Buffer.from(JSON.stringify({version:2,projects:[],projectColors:{},items:[
        {id:'old',content:'旧记录',status:'todo',due:null,project:null,createdAt:1}]}))});
    await page.waitForSelector('.row');
    assert.equal(await page.inputValue('.row select'),'0');
    for (const [name,value] of [['高','2'],['低','0'],['中','1'],['最新高','2']]) {
      assert.equal(await page.inputValue(level),'0');
      await page.fill('#note',name);
      await page.selectOption(level,value);
      await page.click('#save');
    }
    assert.deepEqual(await names(),['最新高','高','中','低','旧记录']);
    await page.selectOption('.row select','0');
    assert.deepEqual(await names(),['高','中','最新高','低','旧记录']);
    await page.click('.remove');
    assert.equal(await page.textContent('#trashCount'),'1');
    await page.click('#undo');
    assert.equal((await names())[0],'高');
    await page.click('.remove');
    assert.equal(await page.textContent('#tabs span'),'4');
    const snapshot = await page.evaluate(()=>JSON.parse(JSON.stringify(parseSnapshot(window.eval('snapshot()')))));
    assert(snapshot.items.some(i=>i.deletedAt && i.priority===2));
    await page.reload();
    assert.deepEqual(await names(),['中','最新高','低','旧记录']);
    await page.click('#openTrash');
    await page.click('#trashList button');
    assert.equal((await names())[0],'高');
    assert.equal(await page.inputValue('.row select'),'2');
    await page.selectOption('#sort','created');
    assert.equal((await names())[0],'最新高');
    for (const width of [1100,941,800,601,420]) {
      await page.setViewportSize({width,height:850});
      const overflow = await page.evaluate(()=>[...document.querySelectorAll('body,.row,#fields,.filters,.priority select')].filter(e=>e.scrollWidth>e.clientWidth+2).map(e=>[e.className,e.scrollWidth,e.clientWidth]));
      console.log(width,overflow);
      if(width===1100 || width===420) await page.screenshot({path:path.join(__dirname,'build',width+'.png')});
      assert.deepEqual(overflow,[]);
    }
    assert.deepEqual(errors,[]);
    console.log('PASS');
  } finally { await browser.close(); }
})().catch(e=>{console.error(e);process.exitCode=1});
