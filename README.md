# 试剂小爪 · FlaskPaw

一只陪你等训练跑完的 Windows 桌宠。平时泡咖啡、偷吃外卖，出图了凑过来看，跑完了跳一下。

<p align="center">
  <img src="docs/flaskpaw.gif" width="320" alt="小爪泡咖啡、吃面、记笔记，任务完成后跳起来庆祝">
</p>

<p align="center">
  <a href="https://github.com/ct723a/FlaskPaw/releases/latest/download/FlaskPaw2.exe"><b>下载桌宠</b></a> ·
  <a href="https://github.com/ct723a/FlaskPaw/releases/latest/download/FlaskPaw2-Windows.zip">带 Python 示例的压缩包</a> ·
  <a href="https://github.com/ct723a/FlaskPaw/releases/latest/download/FlaskPaw-Stickers.zip">表情包</a>
</p>

## 先摸摸耳朵

Windows 64 位，需 .NET Framework 4.8。双击 `FlaskPaw2.exe`，小爪会出现在桌面右下角。

- **点耳朵**，收一个抱抱。**点身体**，看看它在忙什么。
- **按住拖动**，给它换个位置。开启鼠标穿透后，双击托盘图标可以找回它。
- **右键**可以调大小、开省电模式，也能在「表情互动」里分别关掉颜文字和贴纸。

## 跑着训练，去喝杯水

在小爪身上点右键，选一种跟随方式。

| 想看什么 | 选哪个菜单 | 小爪会显示什么 |
| --- | --- | --- |
| PyCharm 里启动的脚本 | 选择进程 | 按 PID 选中运行脚本的 Python 进程，显示运行时长和退出状态 |
| 训练日志 | 选择训练 CSV | 最新一行的 `epoch` 或 `step`，有 `loss` 就一起显示 |
| 刚画好的图 | 监看出图目录 | 保存 PNG、SVG、PDF 等文件时，掏出放大镜 |
| 脚本或单元格 | 跟随 Python / Jupyter | 显示进度，正常结束会跳一下，报错时泪汪汪 |

出图目录可以和一个任务同时监看。

### 试跑八轮

解压带示例的压缩包，打开小爪，在解压目录运行下面的命令。示例用 Python 标准库拟合一条直线，十秒左右就能看到结果。

```powershell
python demo_train.py
```

给自己的脚本添上进度提示，把 [flaskpaw.py](flaskpaw.py) 放到脚本旁边，在每轮结束时传入轮次、总轮数和 loss。

```python
import flaskpaw as paw

with paw.run():
    for epoch in range(1, epochs + 1):
        loss = train_one_epoch()
        paw.progress(epoch, epochs, float(loss))
```

只想知道脚本什么时候结束，可以直接运行 `python -m flaskpaw train.py`。

用本机 Jupyter 的话，在第一个单元格运行下面两行。后续耗时至少 3 秒的单元格跑完时，小爪就会庆祝。试试看 [示例笔记本](demo_notebook.ipynb)。

```python
import flaskpaw as paw
paw.enable_notebook()
```

## 组会每周都有，答辩只有一次

右键打开「小爪手记」，填好名称和时间。组会勾「每周同一天重复」，答辩勾「临近时逐步提醒」。

![从提前一天到答辩当天，小爪换动作，旁边的小钟也会变色](docs/reminders.png)

小爪运行时才会提醒。点它一下确认，忙着的话可以右键选「10 分钟后再提醒」。

[更多用法和本地构建](使用说明.md) · [查看九张科研表情](docs/stickers.png)

## 请小爪喝杯咖啡

小爪免费用。要是它陪你熬过了几轮训练，也欢迎请我喝杯咖啡。☕
