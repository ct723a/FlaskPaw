"""在本地 PyCharm 或终端运行。仅依赖旁边的 flaskpaw.py，示例数据为虚构。"""
import time
import flaskpaw as paw

with paw.run():
    # 对 y=2x 拟合斜率。故意让每轮停留一秒，以便观察桌宠。
    time.sleep(1.5)
    xs = [-2, -1, 0, 1, 2]
    w = 0.0
    for epoch in range(1, 9):
        grad = sum(2*x*(w*x-2*x) for x in xs) / len(xs)
        w -= 0.1*grad
        loss = sum((w*x-2*x)**2 for x in xs) / len(xs)
        paw.progress(epoch, 8, loss)
        print(f"Epoch {epoch}/8  loss={loss:.5f}")
        time.sleep(1)
print("任务完成。")
