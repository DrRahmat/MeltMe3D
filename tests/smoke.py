"""Offline app smoke test using Chromium + Python Playwright, no network/credentials.
Run: python tests/smoke.py . /tmp/melt-screens
"""
from functools import partial
from http.server import ThreadingHTTPServer, SimpleHTTPRequestHandler
from pathlib import Path
from threading import Thread
import sys
import os
import json
from playwright.sync_api import sync_playwright

root = Path(sys.argv[1] if len(sys.argv)>1 else '.').resolve()
out = Path(sys.argv[2] if len(sys.argv)>2 else '/tmp/melt-screens')
out.mkdir(parents=True, exist_ok=True)
assert (root/'web-playable/index.html').read_bytes() == (root/'android-apk/assets/index.html').read_bytes(), 'APK differs from web'
server = ThreadingHTTPServer(('127.0.0.1', 0), partial(SimpleHTTPRequestHandler,directory=str(root)))
Thread(target=server.serve_forever,daemon=True).start()
url=f'http://127.0.0.1:{server.server_port}'
key='MELT_ME_3D_WEB_V1'
reports=[]
try:
 with sync_playwright() as pw:
  browser=pw.chromium.launch(executable_path=os.environ.get('CHROMIUM_PATH'), args=['--no-sandbox','--enable-unsafe-swiftshader','--use-angle=swiftshader','--disable-dev-shm-usage'])
  for label, viewport, path in [('desktop',{'width':1000,'height':750},'/web-playable/'),('mobile',{'width':360,'height':640},'/android-apk/assets/')]:
   context=browser.new_context(viewport=viewport, reduced_motion='reduce' if label=='mobile' else 'no-preference', is_mobile=label=='mobile', has_touch=label=='mobile')
   context.add_init_script('localStorage.setItem("MELT_ME_3D_WEB_V1",JSON.stringify({totalCoins:100, unlockedLevel:2, gfxMode:0, selectedSkin:"crystal",ownedSkins:["crystal"]}));')
   page=context.new_page()
   errors=[]
   page.on('pageerror', lambda e:errors.append(str(e)))
   page.on('console',lambda msg:errors.append(msg.text) if msg.type=='error' and 'favicon' not in msg.text.lower() else None)
   page.goto(url+path,wait_until='domcontentloaded')
   page.wait_for_function('document.querySelector("canvas") && !document.getElementById("menuOverlay").inert')
   page.wait_for_timeout(500)
   page.screenshot(path=str(out/f'{label}-menu.png'))
   assert page.locator('#nextRoute').text_content()=='Dining Table'
   assert 'PAR 40s' in page.locator('#nextRouteMeta').text_content()
   assert page.locator('#hud').get_attribute('aria-hidden')=='true'
   assert page.locator('#btnPlay').inner_text()=='PLAY LEVEL 2'
   page.locator('#btnSkin').click()
   assert page.locator('#skinList button').count()==5
   assert page.get_by_role('button',name='Berry Unlock · 150 coins').is_disabled()
   page.screenshot(path=str(out/f'{label}-locker.png'))
   page.get_by_role('button',name='Glacier Unlock · 80 coins').click()
   saved=page.evaluate(f'JSON.parse(localStorage.getItem("{key}"))')
   assert saved['totalCoins']==20 and saved['selectedSkin']=='glacier' and 'glacier' in saved['ownedSkins']
   assert page.get_by_role('button',name='Glacier Equipped').is_disabled()
   assert page.locator('#skinPreviewName').text_content()=='Glacier'
   assert page.evaluate('window.meltBack()') is True
   assert page.locator('#menuOverlay').get_attribute('aria-hidden')=='false'
   page.locator('#btnLevels').click()
   assert page.locator('#levelList button').count()==5
   assert page.locator('#levelList button:disabled').count()==3
   page.locator('#levelList button').first.click()
   assert page.locator('#routeName').text_content()=='Kitchen Countertop'
   page.wait_for_timeout(450)
   if label=='desktop':
    page.keyboard.down('ArrowUp')
    page.wait_for_function('Number(document.querySelector("#progBar").parentElement.getAttribute("aria-valuenow"))>0',timeout=20000); page.keyboard.up('ArrowUp')
   else:
    # Browser-synthesized pointer drag uses the same touch/pointer entry as the native wrapper.
    page.mouse.move(180,420); page.mouse.down(); page.mouse.move(180,310,steps=6)
    page.wait_for_function('Number(document.querySelector("#progBar").parentElement.getAttribute("aria-valuenow"))>0',timeout=20000); page.mouse.up()
   page.wait_for_function('Number(document.querySelector("#progBar").parentElement.getAttribute("aria-valuenow"))>0',timeout=12000)
   page.screenshot(path=str(out/f'{label}-play.png'))
   page.locator('#btnPause').click()
   timer=page.locator('#hudTime').inner_text()
   page.wait_for_timeout(300)
   assert page.locator('#hudTime').inner_text()==timer
   initial_motion='MOTION: REDUCED' if label=='mobile' else 'MOTION: FULL'
   assert page.locator('#btnMotion').inner_text()==initial_motion
   page.locator('#btnMotion').click()
   assert page.locator('#btnMotion').inner_text()!=initial_motion
   assert page.evaluate("document.documentElement.classList.contains('reduce-motion')")
   if label=='mobile': assert 'Device preference' in page.locator('#motionNote').text_content()
   page.locator('#btnMotion').click()
   page.screenshot(path=str(out/f'{label}-pause.png'))
   page.locator('#btnRestartPause').click()
   page.evaluate("window.dispatchEvent(new Event('melt-native-pause'))")
   assert page.locator('#pauseOverlay').get_attribute('aria-hidden')=='false'
   assert page.evaluate('window.meltBack()') is True
   assert page.locator('#hud').get_attribute('aria-hidden')=='false'
   assert int(page.locator('#iceNum').inner_text().rstrip('%'))>=98
   page.locator('#btnPause').click();page.locator('#btnMenuPause').click()
   assert page.locator('#menuOverlay').get_attribute('aria-hidden')=='false'
   assert not errors, errors
   reports.append({'target':label,'entry':path,'errors':errors,'skinUnlock':True,'levelLocks':True,'inputProgress':True,'pauseTimer':True,'restart':True,'safeAreaWidth':page.evaluate('document.documentElement.scrollWidth===innerWidth'),'routePreview':True,'skinPreview':True,'nativeBackAndSuspendJS':True,'systemReducedMotion':True})
   context.close()
  browser.close()
finally:
 server.shutdown()
(out/'report.json').write_text(json.dumps(reports,indent=2))
print(json.dumps(reports,indent=2))
