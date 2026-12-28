"""Run local offline accessibility/layout checks on Melt Me's actual web entry.
Requires Chromium, Python Playwright, and a local axe-core script (AXE_PATH).
No external network or Android build. Report WCAG A/AA findings, not certification.
"""
from functools import partial
from http.server import ThreadingHTTPServer, SimpleHTTPRequestHandler
from pathlib import Path
from threading import Thread
import os, sys, json
from playwright.sync_api import sync_playwright
root = Path(sys.argv[1] if len(sys.argv)>1 else '.').resolve()
out=Path(sys.argv[2] if len(sys.argv)>2 else '/tmp/melt-accessibility');out.mkdir(parents=True,exist_ok=True)
axe=Path(os.environ['AXE_PATH']).resolve();assert axe.is_file()
server=ThreadingHTTPServer(('127.0.0.1',0),partial(SimpleHTTPRequestHandler,directory=str(root)))
Thread(target=server.serve_forever,daemon=True).start()
results=[]
try:
 with sync_playwright() as pw:
  browser=pw.chromium.launch(executable_path=os.environ.get('CHROMIUM_PATH'), args=['--no-sandbox','--enable-unsafe-swiftshader','--use-angle=swiftshader','--disable-dev-shm-usage'])
  ctx=browser.new_context(viewport={'width':320,'height':560},is_mobile=True,has_touch=True,reduced_motion='reduce')
  ctx.add_init_script('localStorage.setItem("MELT_ME_3D_WEB_V1",JSON.stringify({totalCoins:100, unlockedLevel:2, gfxMode:0}));')
  page=ctx.new_page();page.goto(f'http://127.0.0.1:{server.server_port}/web-playable/',wait_until='domcontentloaded');page.wait_for_function('document.querySelector("canvas") && document.getElementById("hud").inert')
  page.add_script_tag(path=str(axe))
  def audit(name):
   assert page.evaluate('document.documentElement.scrollWidth===innerWidth'),f'{name}: horizontal overflow'
   findings=page.evaluate("async()=>{const r=await axe.run({runOnly:{type:'tag',values:['wcag2a','wcag2aa','wcag21a','wcag21aa']}});return {violations:r.violations.map(v=>({id:v.id,impact:v.impact,nodes:v.nodes.map(n=>({target:n.target,summary:n.failureSummary}))})),passes:r.passes.length,incomplete:r.incomplete.length}}")
   results.append({'screen':name,**findings});page.screenshot(path=str(out/f'{name}-320x560.png'))
  audit('menu')
  page.locator('#btnSkin').click();audit('locker')
  page.locator('#btnCloseSkins').scroll_into_view_if_needed();page.locator('#btnCloseSkins').click()
  page.locator('#btnPlay').click();page.locator('#btnPause').click();audit('pause')
  assert page.locator('#btnResume').is_visible(); page.locator('#btnResume').click();audit('hud')
  ctx.close();browser.close()
finally:
 server.shutdown()
(out/'axe-report.json').write_text(json.dumps(results,indent=2)); print(json.dumps(results,indent=2))
assert not any(r['violations'] for r in results),'WCAG axe violations require review'
