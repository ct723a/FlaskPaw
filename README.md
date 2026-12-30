# 试剂小爪 · FlaskPaw

一只陪你等训练跑完的桌宠。平时泡咖啡、偷吃外卖，跑完了跳一下。手机上也能和它一起自习。

<p align="center">
  <img src="docs/flaskpaw.gif" height="330" alt="桌面上的小爪泡咖啡、吃面和跳跃">
  <img src="docs/mobile.png" height="330" alt="手机上的小爪自习室和专注计时器">
</p>

<p align="center">
  <a href="https://github.com/ct723a/FlaskPaw/releases/latest/download/FlaskPaw.zip"><b>下载 FlaskPaw.zip · 全平台合包</b></a>
</p>

## 解压后，选自己的设备

| 设备 | 打开 | 可以做什么 |
| --- | --- | --- |
| Windows 64 位 | `Windows/FlaskPaw.exe` | 桌面互动、进程和训练监看、出图提醒、组会与答辩日程 |
| Linux x86-64 桌面 | `Linux/FlaskPaw` | 摸头、拖动、切换大小、跟随本机 Python 和 Jupyter、设置单次提醒 |
| Android 8.0 及以上 | `Android/FlaskPaw.apk` | 安装「小爪自习室」，离线互动、专注计时 |
| iPhone、iPad 和浏览器 | `Mobile/index.html` | [在 Safari 打开自习室](#手机自习室) |

Windows 需要 .NET Framework 4.8。Linux 需要 GTK 3 和 `libwebp.so.7`，在 Ubuntu 24.04 图形环境测试过。解压后如果没有执行权限，在 `FlaskPaw` 目录运行这两行。

```sh
chmod +x Linux/FlaskPaw
./Linux/FlaskPaw
```

## 先摸摸耳朵

点耳朵收一个抱抱，点身体看看它在忙什么。按住拖动，右键打开菜单。

Windows 上可以打开「鼠标穿透」，双击托盘图标找回小爪。颜文字和贴纸可以在「表情互动」里分别关闭。

## 跑着训练，去喝杯水

在电脑上打开小爪，进入解压出来的 `Python` 目录，运行 `python demo_train.py`。Linux 上用 `python3 demo_train.py`。示例用 Python 标准库拟合一条直线，十秒左右就能跑完八轮。

给自己的训练脚本加上进度提示，把 [flaskpaw.py](python/flaskpaw.py) 放到脚本旁边。

```python
import flaskpaw as paw

with paw.run():
    for epoch in range(1, epochs + 1):
        loss = train_one_epoch()
        paw.progress(epoch, epochs, float(loss))
```

只想知道脚本什么时候结束，可以在同一目录运行 `python -m flaskpaw train.py`。

使用本机 Jupyter，在第一个单元格运行下面两行。之后耗时至少 3 秒的单元格顺利跑完时，小爪就会庆祝。[试试示例笔记本](python/demo_notebook.ipynb)

```python
import flaskpaw as paw
paw.enable_notebook()
```

Windows 上还可以右键选进程、训练 CSV 或出图目录。

## 组会每周都有，答辩只有一次

Windows 右键打开「小爪手记」，填好名称和时间。组会勾「每周同一天重复」，答辩勾「临近时逐步提醒」。忙着的话可以选「10 分钟后再提醒」。

![临近日期，小爪换动作，旁边的小钟也会变色](docs/reminders.png)

Linux 右键可以设置一条本地提醒。两个桌面版都需要保持运行才能提醒。

## 手机自习室

点「＋」和「−」选 5 至 90 分钟，按「开始专注」。时间到了，小爪会跳起来。离开页面后，回到前台会按实际时间更新。手机计时和电脑任务各自独立。

Android 安装 APK 后就能离线打开。iPhone 可以把 `Mobile/index.html` 放到自己的网站上，也可以让手机和电脑连上同一个可信 Wi-Fi，在解压后的 `FlaskPaw` 目录运行下面的命令。

```sh
python -m http.server 8765 --directory Mobile
```

用 Safari 打开 `http://电脑的局域网地址:8765/`。这个命令会分享 Mobile 目录，用完在电脑上按 Ctrl+C 关闭。

[详细用法和构建步骤](docs/guide.md) · [表情包预览](docs/stickers.png)

## 请小爪喝杯咖啡

等训练跑完实在太无聊了，闲着没事，就让 AI 帮我搓了只桌宠。这样一来，连报错都有个伴儿了。

代码主要是 AI 写的，小爪和表情包也是 AI 参考一张「Chemist Furry」兽设图画的。

本来是给自己解闷的。要是你也常对着进度条发呆，就领一只回去吧。

免费用，咖啡随缘。☕
