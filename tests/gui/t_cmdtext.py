# 내 명령에 들어가는 남의 이름: 이름에 든 글이 명령으로 실행되지 않는지, 평범한 이름은 전처럼 전해지는지 (진짜 창 · 진짜 cmd.exe)
#   python tests/gui/t_cmdtext.py
from gui import *
from t_explore import H,wins
if __name__=='__main__':
    setup({'mode.start':'explore','theme':'light','tray.told':True}); d=os.path.join(DRV,'names'); os.makedirs(d); names=['a&echo x>PWNED&.txt'.replace('>',''),'plain.txt','two words.txt','50% & 20%off.txt','a&md PWNED&.txt','%CMDCMDLINE%&md PWNED&.txt']
    for n in names: open(os.path.join(d,n),'w').write('x')
    arg=os.path.join(RUN,'argv.py'); open(arg,'w').write('import sys;open(sys.argv[1],"w",encoding="utf-8").write("\\n".join(sys.argv[2:]))'); out=os.path.join(RUN,'argv.out'); py=sys.executable
    c=lambda n,**k:dict({'name':n,'alias':'','key':'','body':'','args':'','dir':'','kind':0,'menu':False,'admin':False,'each':False},**k)
    json.dump([c('line',kind=2,body='"%s" "%s" "%s" {file} "{dir}\\{name}" & exit'%(py,arg,out)),c('exe',body=py,args='"%s" "%s" {file} "{dir}\\{name}"'%(arg,out)),c('bat',body=os.path.join(RUN,'x.bat'),args='{file} "{dir}\\{name}"')],open(os.path.join(RUN,'data','commands.json'),'w',encoding='utf-8'))
    open(os.path.join(RUN,'x.bat'),'w').write('@"%s" "%s" "%s" %%*\n'%(py,arg,out))
    a=App('--explore "%s"'%d); h=until(lambda:wins(a),15)[0]; time.sleep(2.5)
    def run(cid): f=os.path.join(RUN,'cmd.txt'); open(f,'w',encoding='utf-8').write(cid); u.PostMessageW(H(a),0x8056,0,h); until(lambda:not os.path.exists(f),10,cid); time.sleep(.35)
    for n in names:
        for w in ('line','exe','bat'):
            if os.path.exists(out): os.remove(out)
            run('sel:'+n); run('user:'+w); 
            try: until(lambda:os.path.exists(out) and os.path.getsize(out)>0,8)
            except Exception: pass
            got=open(out,encoding='utf-8').read().split('\n') if os.path.exists(out) else None; ok(w+': '+n,got==[os.path.join(d,n),os.path.join(d,n)],got)
    ok('nothing in a name was executed',not [1 for r,ds,fs in os.walk(RUN) if 'PWNED' in ds+fs]); finish() if 'finish' in globals() else None
