import sys, traceback, runpy, os
a = sys.argv[sys.argv.index('--') + 1:]; log, done, script = a[0], a[1], a[2]
f = open(log, 'w', buffering=1, encoding='utf8'); sys.stdout = sys.stderr = f; sys.argv = [script] + a[3:]; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); ok = '0'
try:
    runpy.run_path(script, run_name='__main__')
except SystemExit as e: ok = str(e.code or 0)
except BaseException: traceback.print_exc(); ok = '1'
f.flush(); open(done, 'w').write(ok)
