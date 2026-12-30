# 试剂小爪使用说明

[下载合包](https://github.com/ct723a/FlaskPaw/releases/latest/download/FlaskPaw.zip) 后，按设备查看[启动步骤](start.txt)。下面介绍 Windows 桌宠。

在 64 位 Windows 上双击 `Windows/FlaskPaw.exe`，需要 .NET Framework 4.8。更新时先右键「退出小爪」，换上新版再打开。日程会保留。

## 桌面操作

| 操作 | 用法 |
| --- | --- |
| 摸头、递咖啡 | 点耳朵或身体。右键「预览动作」可以逐个看 |
| 调整位置和大小 | 拖动桌宠，右键选择 160、240、320 或 400 像素 |
| 暂时让开鼠标 | 打开「鼠标穿透」。双击托盘图标恢复并移回右下角 |
| 安静一会儿 | 右键可以暂停动画、关闭空闲实验或作息互动 |
| 表情互动 | 颜文字和贴纸可以分别开关。贴纸停留约 3 秒 |

早上 5 点到 11 点泡咖啡，11 点半到下午 1 点半吃面，晚上 9 点半到次日凌晨 2 点打呵欠。每个时段在一次运行中触发一次。电脑累计活跃约一小时，小爪会伸懒腰。离开五分钟后重新计时。

## 小爪手记

1. 右键打开「小爪手记」，填名称、日期和时间，按「添加日程」。
2. 每周组会勾「每周同一天重复」。临近时想多提醒几次，再勾「临近时逐步提醒」。
3. 选中已有日程可以修改或删除。提醒时轻点小爪确认，右键可以推迟 10 分钟。

单次日程按提前 7 天、1 天、1 小时、10 分钟和到点提醒。每周重复的日程从前一天开始。关闭逐步提醒就只在到点时出现。临近截止时新建日程，只会提示当前阶段。

提醒按本机时间计算，静音显示约 20 秒。重新打开小爪时，会补上过去 30 分钟内错过的到点提醒。日程保存在 `%LOCALAPPDATA%\FlaskPaw\plans-v2.tsv`。进程、目录、大小和表情偏好只对本次运行生效。

## 跟随本地任务

- **进程**　输入进程名或 PID，按启动时间认出正在计算的那个 Python 进程。进程退出时显示「进程已退出」。要区分正常完成和报错，使用下面的 Python 接口。
- **训练 CSV**　首行包含 `epoch` 或 `step`，可选 `loss`、`train_loss` 或 `train/loss`。使用逗号分隔的数值表，写完一行记得换行。保留原始轮次，30 分钟无更新后显示等待。
- **出图目录**　监看所选目录的第一层，按文件变更和大小判断保存状态。支持 PNG、SVG、JPG、JPEG、PDF、TIF、TIFF、EPS 和 WebP，可以和一个任务同时使用。
- **本地 VASP 日志**　选本机或已同步的 OUTCAR、OSZICAR。小爪从文件末尾读取电子步、离子步和错误提示。结束段表示程序运行结束，物理收敛情况请看计算输出。

## Python、PyCharm 和 Jupyter

将 `flaskpaw.py` 放在脚本或笔记本旁边。只有 EXE 时可以右键「导出 flaskpaw.py」。打开小爪，默认跟随同一台 Windows 电脑、同一用户的 Python 消息。

| 入口 | 用途 |
| --- | --- |
| `python demo_train.py` | 用标准库拟合一条直线，查看训练过程 |
| `python -m flaskpaw train.py` | 保持原脚本不变，显示开始、结束和报错 |
| `with paw.run():` | 在代码块正常结束时庆祝，出错时提示并保留异常 |
| `paw.progress(epoch, total, loss)` | 从主进程上报进度。loss 可省略，传入时用普通浮点数 |
| `paw.plotted()` | 在保存图片后主动提醒 |
| `paw.enable_notebook()` | 在本地内核跟随后续单元格，默认耗时 3 秒以上才庆祝 |
| `paw.disable_notebook()` | 关闭当前内核的单元格提醒 |

上表中的 `paw` 来自 `import flaskpaw as paw`。示例见 `demo_train.py` 和 `demo_notebook.ipynb`。使用 Keras 时，可以在 `with paw.run():` 内调用 `model.fit(..., callbacks=[paw.keras_callback()])`。

程序从 `%LOCALAPPDATA%\FlaskPaw\activity.tsv` 读取最新一条本机消息，内容包括事件类型、轮次、总数和可选的 loss。多个脚本同时上报时，想固定看某个任务，可以单独选择它的训练 CSV。

## Linux 桌宠

在图形桌面运行 `./Linux/FlaskPaw`，右键可设置一条提醒、暂停跟随 Python、切换大小或退出。提醒保存在用户数据目录 `FlaskPaw/reminder.txt`。使用 XDG 默认设置时，Python 消息在 `~/.local/share/FlaskPaw/activity.tsv`。桌面环境会影响置顶、移动和透明效果。

Linux x86-64 版使用 GTK 3、libwebp.so.7 和 glibc 2.35 及以上。Ubuntu 24.04 缺库时可以安装 `libgtk-3-0t64` 和 `libwebp7`。

## 从源码构建

所有构建命令均从仓库根目录运行。中间文件放在 `checks` 目录，合包输出为根目录的 `FlaskPaw.zip`。

### Windows

```powershell
.\build.ps1
.\checks\Verify.exe
```

编译使用 .NET Framework 的 64 位 C# 编译器，生成 `checks/FlaskPaw.exe`。运行 `.\checks\FlaskPaw.exe --measure` 可做约 17 秒的离屏测试。Python 联动测试需要 matplotlib、jupyter_client、ipykernel，运行 `python checks/python_check.py`。

### 合包

1. 在 Windows 上安装 Node.js 和 sharp，运行 `.\build.ps1 -Portable`。它会从 Windows 版角色渲染器导出 240 帧，生成共享的 WebP 动画数据和手机网页。
2. 在同一份工作目录的 Linux x86-64 环境安装 g++、binutils、pkg-config、libgtk-3-dev、libwebp-dev。在有图形会话的终端运行 `bash tools/linux.sh` 构建并自测。
3. 在 Windows 设置 `JAVA_HOME` 和 `ANDROID_HOME`，使用 JDK 17 或更高版本、Android SDK Platform 35、Build Tools 35.0.0，运行 `.\tools\android.ps1`。首次构建会在 `%LOCALAPPDATA%\FlaskPaw-Build` 下生成本地签名密钥。更新同一安装包要保留这组文件和 Windows 用户环境。
4. 可选网页测试使用 Playwright 和 Chromium，运行 `node checks/mobile.cjs`。可用环境变量 `PAW_BROWSER` 指定浏览器可执行文件路径。
5. 在 Windows 运行 `python tools/bundle.py`，校验各平台程序并生成合包。
