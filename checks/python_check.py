import sys, os, tempfile, subprocess, time, pathlib
from jupyter_client import KernelManager
from pathlib import Path

base=Path(__file__).resolve().parents[1]
os.chdir(base)
sys.path.insert(0,str(base/"python"))
import flaskpaw as fp
with tempfile.TemporaryDirectory() as d:
    os.environ["FLASKPAW_STATUS"]=str(Path(d)/"test.tsv")
    os.environ["MPLBACKEND"]="Agg"
    def read():
        return subprocess.check_output([str(base/"checks/Verify.exe"),"read",str(fp.status_path())]).decode('utf-8-sig').strip()
    with fp.run():
        assert "Python" in read()
        fp.progress(4,9,0.023)
        assert "4/9" in read() and "0.023" in read()
        fp.progress(9,9,0.0001234)
        assert read()=="9/9 · L 0.0001234",read()
    assert "完成" in read()
    try:
        with fp.run():
            raise ValueError('mock failure')
    except ValueError:
        assert "异常" in read()
    else:
        raise AssertionError("exception was swallowed")
    print('OK Python start/progress/complete/error -> Windows reader',flush=True)
    import matplotlib.pyplot as plt
    plt.plot([3,1,0]);plt.savefig(Path(d)/"curve.png");fp.plotted()
    assert "图已导出" in read()
    print('OK Matplotlib export',flush=True)
    km=KernelManager(kernel_name='python3')
    km.kernel_spec.argv[0]=sys.executable
    km.start_kernel(cwd=str(base/"python"))
    try:
        cli=km.blocking_client();cli.start_channels();cli.wait_for_ready(timeout=20)
        def cell(code,status='ok'):
            uid=cli.execute(code,store_history=False)
            while True:
                msg=cli.get_shell_msg(timeout=12)
                if msg["parent_header"].get('msg_id')==uid:
                    assert msg["content"]["status"]==status, str(msg['content'])[:500]
                    return
        cell('import flaskpaw as fp; fp.enable_notebook(0.2)')
        cell('import time; time.sleep(0.45)')
        assert "单元格完成" in read(),read()
        cell("raise ValueError('expected')",'error')
        assert "单元格出错" in read()
        cell("fp.disable_notebook()")
        assert not read()
        print("OK Jupyter kernel completion, exception and unhook",flush=True)
    finally:
        cli.stop_channels();km.shutdown_kernel(now=True)
