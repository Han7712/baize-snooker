# Baize IV

A realistic single-player snooker game for macOS, made with Godot 4.8 and C#. The physics is checked against published high-speed measurements of a real snooker table, and every shot tells you how thick you actually hit the ball.

一款注重拟真的单人斯诺克游戏，用来练瞄准、练走位、冲击单杆。每一杆打完，都会告诉你实际打了多厚、进袋需要多厚、差几毫米。

![球房](Preview/title.jpg)

| | |
|---|---|
| ![俯身瞄准](Preview/aim.jpg) | ![击球后的厚薄反馈](Preview/after.jpg) |
| ![全局视角](Preview/overview.jpg) | ![设置](Preview/settings.jpg) |
| ![袋口](Preview/pocket.jpg) | ![纪录](Preview/honours.jpg) |
| ![皮头、铜箍和白蜡木前节](Preview/cue.jpg) | ![乌木拼接的后把](Preview/butt.jpg) |

## 下载

**[下载 Mac 应用（约 226 MB）](https://github.com/Han7712/baize-snooker/releases/latest)**，不用安装其他东西。

1. 解压，把 Baize IV 拖进「应用程序」。
2. 双击打开。应用没有 Apple 开发者签名，第一次会被 macOS 拦下。
3. 打开「系统设置 › 隐私与安全性」，往下找到 Baize IV，点「仍要打开」。之后正常双击即可。

只在 Apple 芯片的 Mac（M5，macOS 27）上测试过。包里含有 Intel 版本，但没有试过，画面功能可能不可用。

## 从源码运行

需要 macOS、[Godot 4.8 .NET 版](https://godotengine.org/download)和 [.NET 10 SDK](https://dotnet.microsoft.com/download)。在 Apple M5 上开发和测试，其他机型没有试过。

1. 克隆仓库。球房模型约 94 MB，下载需要一点时间。
2. 用 Godot .NET 版打开 `Game/project.godot`，等资源导入完成，按运行。

也可以用命令行，把 `godot` 换成你的 Godot 程序路径：

```sh
cd Game
godot --headless --path . --import
dotnet build Baize.csproj
godot --path .
```

打包成应用：把 `Game/export_presets.example.cfg` 复制为 `Game/export_presets.cfg`，在 Godot 里装好导出模板后导出。

## 四种打法

- **整台对局**：十五红加彩球，完整规则。一个人打，失误后单杆清零，从当前球形继续。没打完的局会自动保存。
- **蛇彩**：十五颗红球沿中线排开，练走位路线。
- **清彩**：黄绿棕蓝粉黑。
- **角度球**：随机出一颗 12° 到 62° 的角度球，打完立刻告诉你偏厚还是偏薄、差几毫米。按 P 可以自己摆。

## 操作

游戏界面是英文，按 / 可以看完整按键表。

| 想做什么 | 怎么做 |
|---|---|
| 精细瞄准 | 双指左右滑。只认手指的移动，松手后的惯性不算。← → 也可以，Shift 更细 |
| 快速转身 | 三指拖动（用的是系统的“三指拖移”），或按住鼠标拖。快扫一下约 80° |
| 俯身、站起 | 双指上下滑，或回车 |
| 换一颗球打 | Q / E 跳到左边、右边的目标球，或直接点那颗球 |
| 全局视角 | Tab。点球选目标，双击直接走过去，点台面标记白球想停的位置 |
| 出杆 | 按住空格拉杆，松开击球，Esc 取消。力度条左侧的短线是上一杆的力度 |
| 击球点 | W A S D，C 回中，或拖动左下角的白球 |
| 回看 | V 慢放碰撞瞬间，R 回到上一杆（对局里用过之后，本局单杆不计入纪录） |
| 角度球 | 打完会停住，空格再打同一颗，N 换下一颗 |

打球时光标自动隐藏，移动鼠标就会出现，停下约一秒后再次隐藏。

两指和三指的灵敏度在 Settings 里分开调，范围 1/4 到 4 倍。如果在系统设置里关掉了“三指拖移”，三指就不再起作用，可以改用按住拖动。

## 关于“看着厚，打着薄”

这是透视造成的，不是碰撞算错了。早期版本的视点离白球只有 0.59 m，白球在画面里比 1.2 m 外的目标球大三倍，连 1/8 球的薄球看上去也像正中全厚。现在做了三件事：

1. 视点退到 0.95 m，接近真人俯身时眼睛的位置，镜头相应收窄。设置里的 Eye distance可以继续拉远到 1.70 m，透视更平，厚薄更容易分辨。
2. 每杆之后显示真实的接触厚度，和进袋需要的厚度并排比较。
3. 袋口改成比赛尺寸，角袋在 1 m 处的容错从 5.9° 收到约 3.2°，打进就是真的瞄准了。

真人俯身看球同样有这种错觉，只是轻一些，所以仍需要练。

## 制作与复现

- `Game/Core`：物理、规则、瞄准几何，不依赖引擎。球台尺寸只写在 `Table.cs`，模型脚本直接读取它。
- `Tools/Validate`：拿引擎逐项对照公开的斯诺克实测数据，结果见 [物理验证报告](QA/physics-report.md)。
- `Tools/PhysicsTest`：物理与规则的回归检查。`Tools/FrameBot`：机器人按完整规则打整局。
- `Tools/Art`：球房模型。`club.py` 建模，`bake.py` 用路径追踪把灯光烘焙进顶点并导出，`parts.json` 是新增物件的尺寸表，`match.py` 核对库边与物理是否一致。完整重建约 7 分钟，`-- --fast` 是低采样试跑，光照结果缓存在 `light.npz`。
- `Tools/panels.py`：菜单的胡桃木边框、皮面和铜牌。
- `Tools/surfaces.py`：木纹、划痕、皮革、台呢、使用痕迹、墙布和挂画，全部由程序生成。其中 `ash` 是球杆专用的白蜡木：年轮按杆身的锥度切出来，箭头纹自然指向杆头。
- 球杆的外形在 `Game/Stage.cs` 的 `BuildCue`，材质在 `Game/Cue.gdshader`。`BAIZE_PROBE=cue` 会从固定角度拍一组近景，方便比较改动。
- `Tools/Sound`：音源、授权与生成脚本。录音来自 Freesound，均为 CC0，详见 [SOURCES.md](Tools/Sound/SOURCES.md)。
- `QA`：测试记录。`Preview`：游戏实机截图。

设置与记录保存在 `~/Library/Application Support/Godot/app_userdata/Baize IV/baize4.cfg`。

## 已知边界

- 台呢、球与球、库边的参数取自 Mathavan 等人对斯诺克台的高速摄像实测，引擎与之逐项对照。超过 3.5 m/s 的库边没有公开数据，是外推值。袋口尺寸没有公开的官方数值，采用爱好者测量的范围。
- 不模拟跳球和滑杆。台呢顺逆毛会让慢球轻微偏移，没有查到可用的实测数据，也没有模拟。
- 没有对手。犯规罚分单独累计，不影响单杆。
