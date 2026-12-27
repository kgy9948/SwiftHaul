# 단축키를 처음 눌러도 바로: 미리 준비하는 동안 아무것도 보이지 않고 포커스도 안 가져감 · 준비 전에 누르면 자리가 먼저 · 색인이 늦게 열려도 친 말을 찾음
#   python tests/gui/t_start.py
from gui import *
from t_pages import probe,PF
dwm=C.windll.dwmapi
def cloaked(h): v=C.c_int(0); dwm.DwmGetWindowAttribute(W.HWND(h),14,C.byref(v),4); return v.value!=0
class GTI(C.Structure): _fields_=[('cb',W.DWORD),('fl',W.DWORD)]+[(n,W.HWND) for n in 'active focus capture menu move caret'.split()]+[('r',W.RECT)]
def act(h): g_=GTI(); g_.cb=C.sizeof(g_); u.GetGUIThreadInfo(u.GetWindowThreadProcessId(h,None),C.byref(g_)); return g_.active,g_.focus
def h0(a):
    try: return host(a)
    except IndexError: return None
def start(form,look,env=None): setup({'mode.start':'search','hot.form':form,'hot.key':'Win+Alt+F','find.look':look,'theme':'dark','tray.told':True}); drive(False); e={'SWIFT_TEST_PROBE':PF,'SWIFT_TEST_MOTION':'1'}; e.update(env or {}); a=App('--tray',e); until(lambda:h0(a),20); return a
def bars(a): return [x for x in a.tops(300) if edits(x)]
def lag(p): return dict((x.split('=')[0],float(x.split('=')[1])) for x in p['lag'].split())
# 앞에 있는 다른 창: 포커스를 빼앗기지 않아야 함
u.CreateWindowExW.restype=W.HWND; other=u.CreateWindowExW(0,'Static','other',0x10CF0000,50,50,400,300,None,None,None,None); u.SetForegroundWindow(other)
for form,look in (('bar','B'),('bar','A'),('window','B')):
    u.SetForegroundWindow(other); a=start(form,look); seen=[]; act_=[]; fgs=set(); t=time.time()
    hw=host(a); FW=u.FindWindowW; FW.restype=W.HWND; nm='찾기 막대' if form=='bar' else 'SwiftSearch'
    while time.time()-t<4.5:   # 쉬지 않고 들여다봄
        b=FW(None,nm)
        if b and u.IsWindowVisible(b): seen.append(cloaked(b) or not u.IsWindowVisible(b))
        act_.append(act(hw)[0]); fgs.add(u.GetForegroundWindow())
    ok('%s %s: made ready out of sight (%d looks at a hidden window)'%(form,look,len(seen)),len(seen)>20 and all(seen),(len(seen),seen.count(False)) if not all(seen) else ''); ok('%s %s: never active meanwhile'%(form,look),not any(act_) and len(fgs)==1,[title(x) for x in set(act_) if x]); p=probe(a); ok('%s %s: ready'%(form,look),'prepared' in p['lag'],p['lag'])
    t0=time.perf_counter()*1000; hot(a); h=until(lambda:bars(a),10)[0]; time.sleep(.4); d=lag(probe(a))['painted']-t0; ok('%s %s: the first press shows it in %.0f ms'%(form,look,d),d<50,d); ok('%s %s: visible for real, words go in'%(form,look),not cloaked(h) and act(h)==(h,edits(h)[0]),(cloaked(h),act(h),h)); typ(edits(h)[0],'사진'); time.sleep(.9); pic(h,'st-%s-%s'%(form,look)); ok('%s %s: typed'%(form,look),title(edits(h)[0])=='사진')
    key(edits(h)[0],0x1B); time.sleep(.3); ok('%s %s: hidden again'%(form,look),not bars(a)); u.PostMessageW(host(a),0x8053,0,0); time.sleep(1.5); ok('%s %s: looking after it shows nothing'%(form,look),not bars(a) and 'touched' in probe(a)['lag']); a.kill(); time.sleep(.4)
# 켜지자마자 누름 + 색인이 3초 늦게 열림
a=start('bar','B',{'SWIFT_TEST_SLOWINDEX':'3000'}); hot(a); first=until(lambda:a.tops(300),10)[0]; who=act(first)[0]; h=until(lambda:bars(a),10)[0]; time.sleep(.3); ok('pressed at once: whatever is there first has the keys',who!=0 and act(h)==(h,edits(h)[0]),(who,act(h))); foot=lambda:[title(c) for c in kids(h) if 'STATIC' in cls(c).upper()]; pic(h,'st-empty'); ok('says that the index is being opened',any('여는 중' in x for x in foot()),foot()); typ(edits(h)[0],'영수증'); time.sleep(.5); pic(h,'st-wait'); h1=rect(h)[3]
until(lambda:rect(h)[3]>h1+100,12,'results by themselves'); time.sleep(.5); pic(h,'st-late'); ok('searched by itself when the index was open',rect(h)[3]>h1+100,(h1,rect(h))); ok('ends',True); a.kill()
s=open(os.path.join(RUN,'data','log.txt'),encoding='utf-8-sig').read() if os.path.exists(os.path.join(RUN,'data','log.txt')) else ''; ok('log is clean','오류' not in s and 'Exception' not in s and '미리' not in s,s[-500:]); print('ok %d fail %d'%tuple(N))
