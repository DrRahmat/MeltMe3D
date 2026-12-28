/** Deterministic game-logic regression test with actual Three.js scene math but no GPU.
 * Uses a minimal DOM/renderer substitute; not a visual or device test.
 * Run with: node tests/logic.mjs
 */
import assert from 'node:assert/strict';
import fs from 'node:fs/promises';
import vm from 'node:vm';
import {createRequire} from 'node:module';
const require = createRequire(import.meta.url);
const {createCanvas} = require('@napi-rs/canvas');
const html = await fs.readFile(new URL('../web-playable/index.html',import.meta.url),'utf8');
assert.equal(html,await fs.readFile(new URL('../android-apk/assets/index.html',import.meta.url),'utf8'));
const library = await fs.readFile(new URL('../web-playable/three.module.js',import.meta.url),'utf8');
const THREE = await import('data:text/javascript;base64,'+Buffer.from(library).toString('base64'));
class Node {
 constructor(tag='div') { this.tag=tag;this.children=[];this.style={};this.attributes={};this.textContent='';this.parentElement=null;this.listeners={};this.inert=false;this.disabled=false;const values=new Set;this.classList={toggle:(name,on)=>on?values.add(name):values.delete(name),add:name=>values.add(name),remove:name=>values.delete(name),contains:name=>values.has(name)}; }
 setAttribute(k,v) { this.attributes[k]=String(v); }
 getAttribute(k) { return this.attributes[k]; }
 appendChild(c) { c.parentElement=this;this.children.push(c); }
 replaceChildren() { this.children=[]; }
 focus() {}
 blur() {}
 addEventListener(event, fn) { this.listeners[event]=fn; }
 querySelector() { return null; }
 hasPointerCapture() { return false; }
}
class Renderer {
 constructor(){this.domElement=new Node('canvas');this.shadowMap={};this.renderCount=0;}
 setSize(){}setPixelRatio(){}render(){this.renderCount++;}
}
const IDs=[...html.matchAll(/\bid="([^"]+)"/g)].map(m=>m[1]);
const nodes=Object.fromEntries(IDs.map(id=>[id,new Node()]));
for(const id of ['iceBar','heatBar','progBar'])nodes[id].parentElement=new Node();
const local=new Map([['MELT_ME_3D_WEB_V1',JSON.stringify({totalCoins:100, unlockedLevel:2, gfxMode:99,selectedSkin:'nonexistent',ownedSkins:null,stars:[100,-2,'bad'],reducedMotion:true})]]);
const document={getElementById:id=>nodes[id],createElement:tag=>tag==='canvas'?createCanvas(512,512):new Node(tag),body:new Node(),documentElement:new Node(),activeElement:null,addEventListener(){}};
const window={innerWidth:360,innerHeight:640,devicePixelRatio:1,matchMedia:()=>({matches:true}),addEventListener(){},AudioContext:null};
let raf=null;
const context=vm.createContext({THREE:{...THREE,WebGLRenderer:Renderer},document,window,localStorage:{getItem:k=>local.get(k),setItem:(k,v)=>local.set(k,v)},requestAnimationFrame:cb=>{raf=cb;},performance:{now:()=>0},navigator:{},console,setTimeout,clearTimeout,Math,Date});
const raw=html.match(/<script type="module">([\s\S]*?)<\/script>/)[1].replace(/import \* as THREE[^;]+;/,'');
vm.runInContext(raw,context,{filename:'MeltMe3D-module.js'});
const evaluate = src => vm.runInContext(src,context);
let now=0;
function frame(){now+=20;assert.ok(raf);raf(now);}
assert.equal(evaluate('save.gfxMode'),2);
assert.equal(evaluate('save.selectedSkin'),'crystal');
assert.equal(evaluate('save.stars.join(",")'),'3,0,0,0,0');
assert.equal(nodes.hud.inert,true);
nodes.btnSkin.onclick();
assert.equal(nodes.skinList.children.length,5);
nodes.skinList.children[1].onclick();
assert.equal(evaluate('save.totalCoins'),20);
assert.equal(evaluate('save.selectedSkin'),'glacier');
assert.equal(nodes.skinList.children[1].disabled,true);
assert.equal(nodes.skinList.children[2].disabled,true);
nodes.btnCloseSkins.onclick();
evaluate('buildLevel(0); resetRun(false)');
assert.equal(nodes.iceNum.textContent,'100%');
assert.equal(nodes.menuOverlay.inert,true);
evaluate('keys.ArrowUp=true');
for(let i=0;i<60;i++)frame();
assert.ok(evaluate('pos.z > 3'),'keyboard moves forward');
nodes.btnPause.onclick();
const stopped=evaluate('[elapsed, pans[0].group.position.x, pos.z].join(",")');
for(let i=0;i<30;i++)frame();
assert.equal(evaluate('[elapsed, pans[0].group.position.x, pos.z].join(",")'),stopped);
nodes.btnResume.onclick();
assert.equal(evaluate('keys.ArrowUp'),false);
evaluate('resetRun(false); volume=.05; runCoins=20;');
frame();
assert.equal(evaluate('state'),'gameover');
assert.equal(evaluate('save.totalCoins'),40);
nodes.btnRevive.onclick();
assert.equal(evaluate('state'),'playing');
evaluate('volume=.05');
frame();
assert.equal(evaluate('state'),'gameover');
assert.equal(evaluate('save.totalCoins'),40,'no second payout');
assert.equal(nodes.btnRevive.disabled,true);
nodes.btnRevive.onclick();
assert.equal(evaluate('state'),'gameover','single-use revive');
nodes.btnRetry.onclick();
assert.equal(evaluate('usedRevive'),false);
evaluate('pos.set(2.9,.45,currentLvl.gates[0].z-.1);vel.set(0,0,10);volume=1;');
frame();
assert.ok(evaluate('pos.z<currentLvl.gates[0].z-.5'),'cannot bypass gate beside post');
evaluate('resetRun(false); pos.set(pans[0].group.position.x,.45,pans[0].group.position.z);');
frame();
const afterHit=evaluate('volume');
for(let i=0;i<5;i++)frame();
assert.ok(evaluate('volume')>afterHit-.03,'pan cooldown avoids per-frame damage');
evaluate('resetRun(false);pos.x=secretObj.x;pos.z=secretObj.z;');
frame();
assert.equal(evaluate('save.totalCoins'),80);
evaluate('resetRun(false)');
assert.equal(evaluate('secretObj.active'),false);
assert.equal(evaluate('save.totalCoins'),80);
evaluate('pos.z=currentLvl.finishZ;volume=.05');
frame();
assert.equal(evaluate('state'),'gameover','melted player cannot also win');
evaluate('resetRun(false);pos.z=currentLvl.finishZ;volume=.8;');
frame();
assert.equal(evaluate('state'),'victory');
assert.equal(evaluate('save.stars[0]'),3);
assert.ok(evaluate('save.totalCoins > 80'));
// Final-pass accessibility and low-resource behavior.
assert.equal(nodes.runBadge.textContent,'NEW PERSONAL BEST');
assert.ok(evaluate('iceMesh.geometry.attributes.position.count > 100'),'rounded ice uses actual 3D geometry');
evaluate('save.gfxMode=0; applyQuality()'); assert.equal(evaluate('iceMat.transmission'),0);
evaluate('save.gfxMode=2; applyQuality()'); assert.equal(evaluate('iceMat.transmission'),.74);
evaluate('resetRun(true); save.reducedMotion=false; refreshMeta()');
assert.equal(evaluate('motionReduced()'),true,'device-wide reduced motion stays effective');
for(let i=0;i<5;i++)frame();
const idleDraws=evaluate('renderer.renderCount'); for(let i=0;i<20;i++)frame();
assert.equal(evaluate('renderer.renderCount'),idleDraws,'static reduced-motion menu renders no redundant frames');
nodes.btnPlay.onclick(); frame();
assert.equal(evaluate('window.meltBack()'),true); assert.equal(evaluate('state'),'paused');
assert.equal(evaluate('window.meltBack()'),true); assert.equal(evaluate('state'),'playing');
evaluate('renderer.domElement.listeners.webglcontextlost({preventDefault(){}})');
assert.equal(evaluate('state'),'paused'); assert.equal(nodes.btnResume.disabled,true);
nodes.btnResume.onclick(); assert.equal(evaluate('state'),'paused','lost graphics cannot resume');
evaluate('renderer.domElement.listeners.webglcontextrestored()'); assert.equal(nodes.btnResume.disabled,false);
nodes.btnResume.onclick(); assert.equal(evaluate('state'),'playing');
evaluate('pauseOnInterrupt()'); assert.equal(evaluate('state'),'paused');
evaluate('localStorage.setItem=()=>{throw new Error("Storage unavailable")}; persist()');
assert.match(nodes.saveStatus.textContent,/cannot save/);
console.log('PASS: final rounded geometry, quality mode, OS reduced motion, idle render suppression, native Back routing, context recovery, suspend, storage failure, and personal best.');
console.log('PASS: save migration, locker, keyboard movement, paused time and hazards, input cleanup, one-time revive, no duplicate coin or diamond rewards, retry, gate collision, pan hit cooldown and win/fail precedence; simulated renderer only.');
