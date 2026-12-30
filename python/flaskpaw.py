"""Local FlaskPaw events. Standard library only. No socket, IDE inspection, or source logging."""
import contextlib
import math
import os
from pathlib import Path
import sys
import tempfile
import threading
import time

def status_path():
    if os.environ.get("FLASKPAW_STATUS"):
        return Path(os.environ["FLASKPAW_STATUS"])
    if os.name == "nt":
        root = Path(os.environ.get("LOCALAPPDATA") or (Path.home() / "AppData" / "Local"))
    else:
        root = Path(os.environ.get("XDG_DATA_HOME") or (Path.home() / ".local" / "share"))
    return root / "FlaskPaw" / "activity.tsv"

_lock = threading.Lock()
_last_progress = 0.0
_notebook = None
_signal = 0
_latest = ""

def _emit(event, step=0, total=0, loss=None):
    """Best effort only. An inaccessible status file must not stop training."""
    global _signal, _latest
    tmp = None
    try:
        metric = "-"
        if isinstance(loss, (int, float)) and math.isfinite(loss):
            metric = format(loss, ".4g")
        target = status_path()
        with _lock:
            target.parent.mkdir(exist_ok=True, parents=True)
            with tempfile.NamedTemporaryFile(mode="w", encoding="ascii", dir=target.parent,
                                             delete=False, prefix=".paw-") as stream:
                tmp = Path(stream.name)
                stream.write(f"paw2\t{event}\t{int(step)}\t{int(total)}\t{metric}\n")
            os.replace(tmp, target)
            _signal += 1
            _latest = event
        return True
    except (TypeError, ValueError, OverflowError, OSError):
        if tmp is not None:
            try:
                tmp.unlink()
            except OSError:
                pass
        return False

def progress(epoch, total, loss=None):
    """One-based epochs. Pass an ordinary number for loss, not a GPU tensor."""
    global _last_progress
    now = time.monotonic()
    if now - _last_progress < 0.4 and epoch != total:
        return
    _last_progress = now
    return _emit("progress", epoch, total, loss)

def plotted():
    """Call after savefig or show for an explicit figure notification."""
    return _emit("plot")

def done():
    return _emit("done")

def failed():
    return _emit("error")

@contextlib.contextmanager
def run():
    """Notify on entry/exit without consuming user exceptions or interrupts."""
    _emit("start")
    try:
        yield
    except KeyboardInterrupt:
        _emit("stopped")
        raise
    except SystemExit as exc:
        done() if exc.code in (None, 0) else failed()
        raise
    except BaseException:
        failed()
        raise
    else:
        done()

def disable_notebook():
    global _notebook
    if _notebook is None:
        return
    ip, before, after = _notebook
    ip.events.unregister("pre_run_cell", before)
    ip.events.unregister("post_run_cell", after)
    _notebook = None
    _emit("idle")

def enable_notebook(min_seconds=3.0):
    """Watch future cells on this kernel only. No cell content is read or sent."""
    global _notebook
    from IPython import get_ipython
    ip = get_ipython()
    if ip is None:
        raise RuntimeError("Run this inside an IPython / Jupyter kernel")
    disable_notebook()
    threshold = max(0.0, float(min_seconds))
    execution = {}
    def before(*args, **kwargs):
        execution["start"] = time.monotonic()
        _emit("cell")
        execution["initial"] = _signal
    def after(result=None, **kwargs):
        start = execution.pop("start", None)
        if start is None or result is None:
            return
        if getattr(result, "success", False):
            if _signal != execution["initial"] and _latest != "progress":
                # Preserve plot, training, or explicit completion notifications.
                return
            _emit("cell_done" if time.monotonic()-start >= threshold else "idle")
        elif isinstance(getattr(result, "error_in_exec", None), KeyboardInterrupt):
            _emit("stopped")
        else:
            _emit("cell_error")
    ip.events.register("pre_run_cell", before)
    ip.events.register("post_run_cell", after)
    _notebook = ip, before, after

def keras_callback():
    """Optional Keras adapter. Use inside with run() to capture exceptions."""
    from keras.callbacks import Callback
    class PawCallback(Callback):
        def on_train_begin(self, logs=None):
            _emit("start")
        def on_epoch_end(self, epoch, logs=None):
            progress(epoch+1, self.params.get("epochs") or 0, (logs or {}).get("loss"))
        def on_train_end(self, logs=None):
            done()
    return PawCallback()

if __name__ == "__main__":
    if len(sys.argv) > 1:
        import runpy
        sys.argv = sys.argv[1:]
        sys.path[0] = str(Path(sys.argv[0]).resolve().parent)
        _emit("start")
        try:
            runpy.run_path(sys.argv[0], run_name="__main__")
        except SystemExit as e:
            done() if e.code in (None, 0) else failed()
            raise
        except KeyboardInterrupt:
            _emit("stopped")
            raise
        except BaseException:
            failed()
            raise
        else:
            done()
    else:
        print("FlaskPaw demo:", status_path())
        with run():
            time.sleep(1.4)
            for i in range(1, 7):
                progress(i, 6, 1/(i*i))
                time.sleep(1.1)
            plotted()
            time.sleep(2.5)
