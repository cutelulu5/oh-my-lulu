# Oh My Lulu · 噜噜桌宠

噜噜和噜妹是两只会陪你工作、也会催你下班的 **3D 桌宠**，支持 Windows 和 Linux（X11）。把头顶的橘子拖到嘴边，噜噜会捧着脸嚼起来。在噜妹身旁挥挥鼠标，她会举起爪子等你击掌。还可以带它们散步、换衣服，或把日程交给它们，开会前 3 分钟就能收到提醒。

<p align="center">
  <a href="https://github.com/cutelulu5/oh-my-lulu/releases/latest/download/OhMyLulu-Setup.exe"><strong>下载 Windows 安装包 v1.18.0</strong></a> ·
  <a href="https://github.com/cutelulu5/oh-my-lulu/releases/download/v1.17.0/oh-my-lulu_1.17.0-1_amd64.deb"><strong>Linux x86-64 安装包 v1.17.0</strong></a> ·
  <a href="https://github.com/cutelulu5/oh-my-lulu/releases/download/v1.17.0/oh-my-lulu_1.17.0-1_arm64.deb"><strong>Linux ARM64 安装包 v1.17.0</strong></a> ·
  <a href="https://github.com/cutelulu5/oh-my-lulu/releases/download/v1.17.0/oh-my-lulu-1.17.0-linux-x86_64.tar.gz"><strong>Linux x86-64 便携包 v1.17.0</strong></a>
</p>

<p align="center">
  <a href="#quick-start">Windows 安装</a> ·
  <a href="#linux">Linux / UKUI 启动</a> ·
  <a href="#reminders">看日程提醒</a> ·
  <a href="#play">看互动演示</a> ·
  <a href="#wardrobe">挑一套衣服</a> ·
  <a href="#development">开发与测试</a>
</p>

<p align="center">
  <img src="Preview/Lulu.png" width="610" alt="左边是戴橘子帽、穿樱桃短裤的噜噜，右边是戴荷叶边帽、穿粉色连体衣的噜妹">
</p>

<p align="center">噜噜和噜妹可以随时切换，桌面上一次出现一位。无需账号，离线也能用。</p>

<a name="quick-start"></a>

## 在 Windows 上第一次使用

适用于 Windows 10 和 Windows 11。只要下载一个安装文件，无需解压、安装开发工具或输入命令。

1. [下载 OhMyLulu-Setup.exe](https://github.com/cutelulu5/oh-my-lulu/releases/latest/download/OhMyLulu-Setup.exe)。在 [发行版页面](https://github.com/cutelulu5/oh-my-lulu/releases) 也可以展开 **Assets**，选择同名的 `.exe` 文件。
2. 双击下载好的文件，点 **「安装并启动」**。如果希望每天开电脑就见到它，安装时勾选 **「开机自启」**。
3. 噜噜会在桌面右下角向你招手。**左键拖动身体**可以换位置，**右键拖动**可以旋转看造型，**右键轻点**可以选择玩法、换成噜妹、调整大小或添加日程。

<details>
<summary>看看安装界面</summary>

<p align="center">
  <img src="Preview/Installer.png" width="540" alt="中文安装窗口，默认创建桌面快捷方式，可勾选开机自启，点击安装并启动即可">
</p>

</details>

**开机自启默认关闭。** 以后随时可以右键点桌宠，在「设置」中打开或关闭「登录时启动」。它只对当前 Windows 账户生效，在你登录后运行。平时也可以从桌面快捷方式或开始菜单打开 **Oh My Lulu 噜噜桌宠**。

<a name="linux"></a>

## 在 Linux / UKUI 上使用

**Linux 下载包目前为 v1.17.0**。要体验 v1.18.0 的配色试衣间和 3D 旋转，请按[源码构建说明](#linux-build)编译。

支持 **x86-64 和 ARM64 的 Linux X11 桌面**。在 Debian、openKylin 等系统上运行 `dpkg --print-architecture`，按输出选择安装包。用 `echo "$XDG_SESSION_TYPE"` 检查当前会话，应显示 `x11`。暂不支持 Wayland。

已在 openKylin 3.0 的 UKUI 会话上试运行。ARM64 版通过了 QEMU 模拟环境下的桌面测试，尚未在实体 ARM 设备上验证。

| 选择一个版本 | 如何启动 |
| --- | --- |
| [amd64 安装包（.deb）](https://github.com/cutelulu5/oh-my-lulu/releases/download/v1.17.0/oh-my-lulu_1.17.0-1_amd64.deb) | 适用于 x86-64。用系统软件包安装器打开文件，安装后在应用菜单里搜索「噜噜桌宠」。 |
| [arm64 安装包（.deb）](https://github.com/cutelulu5/oh-my-lulu/releases/download/v1.17.0/oh-my-lulu_1.17.0-1_arm64.deb) | 适用于 64 位 ARM（AArch64）。可用系统软件包安装器打开，或按下方命令校验并安装。 |
| [x86-64 便携包（.tar.gz）](https://github.com/cutelulu5/oh-my-lulu/releases/download/v1.17.0/oh-my-lulu-1.17.0-linux-x86_64.tar.gz) | 解压，在解压出的文件夹中打开终端，运行 `./oh-my-lulu`。 |
| [ARM64 便携包（.tar.gz）](https://github.com/cutelulu5/oh-my-lulu/releases/download/v1.17.0/oh-my-lulu-1.17.0-linux-aarch64.tar.gz) | 适用于 64 位 ARM。解压后在文件夹中运行 `./oh-my-lulu`。 |
| [从源码构建](#linux-build) | 在项目目录中执行 `./build-linux.sh`，然后运行 `./dist/oh-my-lulu`。 |

v1.17.0 使用系统的 Qt 5 和 X11，无需另装 .NET 运行时或 Wine。ARM64 版需要 glibc 2.34 或更高版本，x86-64 版需要 glibc 2.38 或更高版本。其他发行版请先检查依赖，必要时在本机构建。

**ARM64 命令行安装**　将安装包和 [SHA-256 校验文件](https://github.com/cutelulu5/oh-my-lulu/releases/download/v1.17.0/oh-my-lulu_1.17.0-1_arm64.deb.sha256) 下载到同一目录，在该目录中运行以下命令。

```bash
sha256sum -c oh-my-lulu_1.17.0-1_arm64.deb.sha256 && sudo apt install ./oh-my-lulu_1.17.0-1_arm64.deb
```

- **试运行**　安装版执行 `oh-my-lulu --check`，便携版执行 `./oh-my-lulu --check`。桌宠会显示约 3 秒，输出缩放、合成器及托盘状态，然后退出。检查模式不会读写个人偏好和日程。
- **托盘**　从 v1.14.1 起，桌宠启动后照常显示，任务栏只保留右侧系统托盘里的头像。按住身体可以拖动，右键点桌宠或单击托盘头像打开面板，按 Esc 收起面板。
- **隐藏和退出**　关闭桌宠窗口会暂时隐藏桌宠，提醒继续运行。单击托盘头像可恢复显示。没有系统托盘或开启了鼠标穿透时，再次启动同一程序就能显示桌宠并关闭穿透。要完全退出，请右键点托盘头像或打开面板，选择「退出」。
- **登录时启动**　默认关闭。打开「设置 → 登录时启动」才会写入当前用户的 `~/.config/autostart/oh-my-lulu.desktop`。移动可执行文件后请重新开启。卸载前请先关闭此项。
- **本地数据**　偏好和日程位于 `~/.config/oh-my-lulu/`。设置过绝对路径 `XDG_CONFIG_HOME` 时，用该路径替代 `~/.config`。退出桌宠后可以备份或迁移 `preferences.ini` 和 `reminders.xml`。

<details>
<summary>查看 Linux 版的实际运行画面（175% 缩放）</summary>

<p align="center">
  <a href="Preview/Linux.png"><img src="Preview/Linux.png" width="460" alt="Linux 版的噜噜在桌面挥手，左侧打开了陪伴面板"></a>
  <a href="Preview/LinuxPlanner.png"><img src="Preview/LinuxPlanner.png" width="500" alt="Linux 版日程窗口，展示两条示例日程和日常提醒"></a>
</p>

</details>

开启桌面合成可以显示半透明效果。关闭合成时，程序仍按角色轮廓显示和接收点击，但无法渐变透明。Linux 版「偷吃图标」使用自己画的爱心文件夹，不读取桌面文件或真实图标。

<a name="reminders"></a>

## 让噜噜帮你记日程

比如约好了 **15:00 和噜噜喝橘子茶**，到 **14:57**，噜妹就会跳出来打招呼。下图左边是添加日程的界面，右边是这次提醒的实际动画。点击图片可以放大查看。

<table>
  <tr>
    <td width="62%" align="center"><a href="Preview/Planner.png"><img src="Preview/Planner.png" width="100%" alt="日程管理窗口，正在添加下午三点的橘子茶会，右侧可设置休息、午饭和下班提醒"></a></td>
    <td width="38%" align="center"><a href="Preview/web/Reminder.webp"><img src="Preview/web/Reminder.webp" width="100%" alt="橘子茶会开始前 3 分钟，噜妹放大，带着提醒气泡挥手跳舞"></a></td>
  </tr>
</table>

右键点桌宠 → **日程提醒** → 填写名称、日期和时间 → **添加日程**。点击列表里的日程可以编辑或删除，误删后可以撤销。想先看一眼效果，点对应的「预览」即可，试播不会添加日程。

| 提醒 | 默认时间 | 可以调整什么 |
| --- | --- | --- |
| 📅 日程 | 开始前 **3 分钟** | 仅一次、每天、工作日（周一至周五）或每周重复 |
| ☕ 休息 | 连续工作 **60 分钟** | 间隔可设为 1～480 分钟。连续 5 分钟未操作键鼠后重新计时 |
| 🍜 午饭 | 每天 **11:30** | 自选用餐时间，可单独关闭 |
| 🌇 下班 | 每天 **18:00** | 自选下班时间，可单独关闭。午饭和下班也可一起限定为周一至周五 |

提醒时，桌宠会随机跳舞、蹦跳或变橘子。休息提醒还会告诉你这次连续工作了多久。它不会抢走输入焦点，约 11 秒后自动收起。未开启鼠标穿透时，点角色或气泡就能提前收起。

**提醒按电脑本地时间触发，需要桌宠正在运行。** 暂时隐藏桌宠、关闭对话气泡或空闲互动时，提醒仍然有效。退出程序或电脑睡眠期间无法弹出。添加日程或启动桌宠时，如果离开始已不足 3 分钟，会尽快提醒。已开始的日程不会补弹。

<a name="play"></a>

## 和它玩

从 **1.13.0** 起，右键点桌宠 → **「玩耍」**，可以喂橘子、击掌，或让它跟着你走。两位角色穿哪套衣服都能玩。

<table>
  <tr>
    <td width="28%" align="center"><a href="Preview/Play.png"><img src="Preview/Play.png" width="100%" alt="玩耍页里的喂橘子、击个掌和跟我走"></a></td>
    <td width="72%" align="center"><a href="Preview/web/Play.webp"><img src="Preview/web/Play.webp" width="100%" alt="把橘子拖到嘴边，在身旁挥手后点掌心，按住脸颊贴贴，让桌宠跟着鼠标走"></a></td>
  </tr>
</table>

| 玩法 | 怎么玩 |
| --- | --- |
| 喂橘子 | 直接拖动头顶的橘子，看到嘴边冒出爱心就松手。它会嚼几口，再长出一颗新橘子。没送到嘴边，橘子会弹回去。选了「喂橘子」或它主动讨吃的时，也可以轻点发光的橘子。 |
| 击个掌 | 在它安静坐着时，在脸旁的空白处左右挥动鼠标几次，或选「击个掌」。点一下亮起的掌心，它会眨眼蹦起来。 |
| 贴贴 | 按住脸颊约半秒，它会闭眼依偎。松手送你一颗心，按住再移动仍能把它抱走。 |
| 跟我走 | 选「跟我走」，在当前屏幕上左右移动鼠标。它会迈着小短腿跟上，靠近就停，换边又会跟过来。约 15 秒后坐下，点它也能提前停下。 |

开启「空闲互动」后，桌宠偶尔也会主动伸爪或讨橘子。**关掉对话气泡仍能看着光圈玩**。开启「鼠标穿透」时，它不会发起这两种邀请。要恢复触摸，点托盘头像 →「设置」→ 关闭「鼠标穿透」。

### 还有这些小动作

<table>
  <tr>
    <td width="29%" align="center"><a href="Preview/Panel.png"><img src="Preview/Panel.png" width="100%" alt="右键点桌宠，在陪伴页试试散步、趴窗、工作鼓励和偷吃图标"></a></td>
    <td width="71%" align="center"><a href="Preview/web/Demo.webp"><img src="Preview/web/Demo.webp" width="100%" alt="16 秒互动演示，展示角色切换、视线跟随、点击和表演"></a></td>
  </tr>
</table>

| 试试这个动作 | 看它怎么回应 |
| --- | --- |
| 把鼠标停在它身上 2 秒 | 慢慢显形，朝你露齿笑 |
| 点脸，或在头上来回轻轻扫几下 | 双手托腮，慢慢眨眼，把头靠向手心 |
| 点肚子、手或脚 | 分别触发大笑、比心或蹦跳 |
| 点头顶的橘子，趁它飞起来再点一次 | 接住橘子，送你一颗心 |
| 双击角色 | 随机戴墨镜跳舞或转圈 |
| 按住右键拖动角色 | 角色会保持闭嘴微笑。左右拖动可连续旋转 360°，上下拖动可俯视或仰视。松开后会保持 8 秒，再慢慢转回正面坐下。 |
| 在面板里选「哭哭」，再点它一下 | 眼角飞出小泪珠，得到安慰后回你一个比心 |

<p align="center">
  <a href="Preview/Expressions.png"><img src="Preview/Expressions.png" width="590" alt="噜噜和噜妹的微笑、露齿大笑和哭哭表情对照"></a><br>
  <a href="Preview/Angles.png">再看看它们是怎么跟着光标转头的</a>
</p>

<a name="wardrobe"></a>

### 给它换套衣服

右键点桌宠 → **「换肤」** → 点喜欢的造型，马上就能穿上。点上方头像可以在同一页给另一位挑衣服。噜噜和噜妹各自记住最后一套，重启后继续穿，日程提醒时也会穿着它出场。

**1.18.0 新增 19 套造型**，噜噜和噜妹现在各有 **18 套内置造型**，自己配色保存的皮肤排在后面。滚动鼠标滚轮、上下拖动卡片或拖动右侧滚动条，就能在同一页浏览全部造型。键盘也可以用 **↑ / ↓** 逐排移动，用 **Home / End** 跳到首尾，按 **Enter** 换上。切换头像时衣橱会停在原处，方便两位试穿同款。

**想看看背后的书包和蝴蝶结？** 开着衣橱，在桌面上的角色身上按住右键拖动，它会站起来让你转一圈。面板开着时会保持选好的角度，换衣服或切换角色也能接着看。关闭面板后会自动回正，左键点它也可以立即恢复互动。

<p align="center">
  <a href="Preview/Rotation.png"><img src="Preview/Rotation.png" width="590" alt="从正面、斜上方、侧面和背面看噜噜的围裙和噜妹的书包"></a>
</p>

噜噜的橘子短裤在第 3 排第 3 件。从第 4 排开始是书包、围巾、背带、棉服、运动装、毛衣、围裙和海军领八组搭配。第 6 排末尾分别是噜噜的蜜桃睡衣和噜妹的柠檬雨靴。[查看这 19 套新装的站姿](Preview/Collection.png)。

前几排还保留了 1.17.0 的两套圣诞装。

- **噜噜 · 圣诞围巾装**（第 3 排第 2 件）红帽子配绿白条纹围巾，胸前挎着戴耳罩的小包。帽沿上方的橘子仍然可以拿来喂它。
- **噜妹 · 圣诞蕾丝裙**（第 3 排第 3 件）白色花边领配蝴蝶结，红裙上绣着圣诞树和雪花。坐下时裙摆会铺在膝盖上。

<p align="center">
  <a href="Preview/Christmas.png"><img src="Preview/Christmas.png" width="590" alt="穿圣诞蕾丝裙的噜妹和穿圣诞围巾装的噜噜"></a><br>
  <a href="Preview/Winter.png">查看 1.16.0 的豆沙粉裙、圣诞背带裙和圣诞彩带装</a> ·
  <a href="Preview/Outfits.png">查看全部 36 套造型</a> ·
  <a href="Preview/Skins.png">查看换肤面板</a>
</p>

### 自己配色，存成新皮肤

在 **「换肤」** 页底部点 **「配色试衣间」**，从左边挑选角色和衣服。试穿时桌宠还会穿着原来的衣服，只有点了保存才会换装。

1. 在预览上拖动角色，或点下方的角度按钮。右上角可以切换站姿和坐姿。
2. 点模型上的衣服或右侧的区域名称。比如想让柠檬雨靴换个颜色，只要点「雨靴」，衣领和纽扣会保留原色。选择「书包口袋」会自动转到背面。
3. 拖动 R、G、B 滑块，点数字输入 0 至 255，或输入六位十六进制色值，如 `#9DBFE2`。按住「按住对比」查看原色。19 套新装还可以试穿[「奶油浅彩」和「晴夏果色」](Preview/Colors.png)。
4. 填写名字，点 **「保存并穿上」**。保存的款式可以在衣橱里反复穿，也可以回到试衣间继续修改、另存一份或删除。两位的自定义皮肤分别保存在本机。

<p align="center">
  <a href="Preview/Studio.png"><img src="Preview/Studio.png" width="720" alt="配色试衣间，选中噜妹的雨靴并单独调整 RGB"></a>
</p>

### 陪你散步，给你打气

右键点桌宠，打开 **「陪伴」**。四种互动都有独立开关，默认开启。关掉自动互动后，仍然可以点卡片下方的按钮体验一次。

<p align="center">
  <a href="Preview/web/Walk.webp"><img src="Preview/web/Walk.webp" width="604" alt="穿晴空水手装的噜噜站起来走到另一边，坐下挥手打气，换成草莓野餐装的噜妹走回来"></a><br>
  散步和鼓励演示，背景是示例壁纸
</p>

- **随机散步**　在同一窗口工作约 10 秒后，桌宠有机会起身散步或趴窗。两项都开着时随机选择，在桌面上也能散步。点 **「走一走」** 可以立刻出发。现在它会迈更小的步子，走得更远。在标准大小、100% 显示缩放且空间充足时，一次横向走约 290～490 像素。自动散步会避开出发时的鼠标位置。点它可以中途叫停，重启后也会记住新位置。想让它固定在一处，关掉随机散步即可。
- **趴窗陪伴**　它会搭着窗沿探出头，跟着光标转动眼睛。窗口最大化或上方空间不足时，它会头朝上扒着窗面，交替伸爪、蹬脚。鼠标仍能点到下面的标签页和按钮。切换应用或结束趴窗后，它会回到最近一次停留的位置。点「试一试」可以先看爬窗，再看探头。
- **工作鼓励**　累计活跃工作约 1 分钟后，它会挥手送来第一句鼓励，比如「你负责发光，我负责鼓掌！」之后默认每隔 **5 分钟** 说一句，也可以改成 1、3 或 10 分钟。20 句鼓励语随机轮换，以文字气泡显示。点 **「夸夸我」** 可以马上看一句。关掉「工作鼓励」或「设置」里的「对话气泡」就会暂停自动鼓励。
- **偷吃图标**　Windows 上先露出桌面图标，Linux 上会自动出现一个爱心文件夹。等到「空闲互动」设定的时间（默认 30 秒）。它会偷瞄两眼，吸走一枚图标，捧着脸嚼几口。你再移动鼠标或敲键盘，它就会先坏笑、眨眼，再把图标吐回去。每次离开最多偷吃一次。关闭「空闲互动」也会暂停自动偷吃。

**图标一直在原位。** Windows 版用可以点穿的动画盖住图标，再让临时副本飞进嘴里。它不会移动、隐藏或删除真实图标和文件。日程和日常提醒会优先弹出。

### 工作时少挡一点

右键点桌宠 → [「设置」](Preview/Settings.png)，可以调整大小、透明度和以下选项。

- **笑容大小**　拖动滑杆预览露齿笑，也可以点右侧数值输入 70%～130%，默认 100%。噜噜和噜妹的所有皮肤共用这一设置，松手后自动保存。门牙和牙缝大小保持不变，右键旋转和配色试衣间里仍然是闭嘴微笑。
- **空闲时半透明**　默认在动作结束后立即变淡。关掉开关可以让桌宠始终清晰显示。表演、拖动和提醒时也会完整显形。
- **透明度和等待时间**　拖动滑杆，或点右边的数值直接输入。透明度可设为 10%～90%，默认 50%，数值越大越淡。等待时间可设为 0～300 秒，0 表示立即。比如设为 65% 和 12 秒，动作结束 12 秒后，噜噜就会淡到 65% 透明。
- **空闲互动**　默认 30 秒没有键鼠操作，它就会来找你玩。也可以设成 1 分钟、3 分钟或关闭。这和桌宠什么时候变透明分开设置。
- **设置面板**　打开时会尽量避开桌宠。点面板外或按 Esc 可以收起，按住标题栏或空白处仍然可以拖动。
- **鼠标穿透**　开启后可以直接操作桌宠背后的窗口。想恢复互动时，点任务栏通知区域的水豚头像，在面板里关闭「鼠标穿透」。

## 找回桌宠、更新与卸载

- **找回桌宠**　选「暂时隐藏」后，单击任务栏通知区域的水豚头像即可恢复显示。也可以再次启动 Oh My Lulu，唤回桌宠并关闭鼠标穿透。
- **Linux 更新和卸载**　先退出桌宠。便携版可以直接替换或移除可执行文件，安装版用系统软件包管理器更新或卸载 `oh-my-lulu`。个人数据会保留。
- **Windows 更新**　右键点桌宠，选择「退出」，再运行新版安装包。安装在当前用户目录，更新时会沿用桌面快捷方式和开机自启的选择。
- **Windows 卸载**　先退出桌宠，在 Windows 设置的「应用」中找到 **Oh My Lulu 噜噜桌宠**，选择「卸载」。程序、快捷方式和对应的自启项会移除，日程和偏好会保留，方便以后重新安装。

<details>
<summary>本地数据、隐私和备份</summary>

光标跟随使用当前指针坐标，连续工作时长根据系统报告的键鼠空闲时间估算。Windows 版面板打开时会检测鼠标按下，以便在点到面板外时收起。桌宠不读取其他应用里的输入内容，不截屏，也不保存鼠标轨迹。

散步、趴窗和工作鼓励根据系统提供的前台窗口类型、位置、尺寸和键鼠空闲时间安排。Linux 版从 X11 获取窗口信息，通过 XSync 的 IDLETIME 计数器判断空闲时长。鼓励语内置在程序中，无需联网。Windows 版偷吃时，通过 Windows Shell 获取图标的位置和一张临时图标。程序不收集窗口标题或文件名，也不会把图标存到磁盘。可以在陪伴页分别关闭这些互动。

两位角色共用同一份数据。Windows 路径为 `%LOCALAPPDATA%\LuluDesk`，Linux 默认路径为 `~/.config/oh-my-lulu`。

| 文件 | 内容 |
| --- | --- |
| `preferences.ini` | 角色、各自的皮肤和自定义配色、大小、最新停留位置、透明度、等待时间和互动偏好 |
| `reminders.xml` | 日程名称、时间、重复规则、日常提醒设置和最近提醒时间，以明文保存 |
| `error.log` | Windows 遇到未处理异常时生成的诊断信息，Linux 版将错误输出到终端 |

备份或迁移时，先退出程序，再复制已有的 `preferences.ini` 和 `reminders.xml`。反馈问题前请隐去日程、用户名和本机路径。

</details>

<a name="development"></a>

## 开发与测试

两个版本共用 C# 实现的软件渲染器、模型、衣服、动作、面板绘制和提醒逻辑。Windows 使用 WinForms，Linux 使用 Qt 5 和 X11。

<a name="linux-build"></a>

### 构建 Linux 版

准备 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)、C++17、Clang、zlib、Qt 5 及 X11 开发库。在 openKylin / Debian 系统上可用以下命令安装 SDK 之外的构建依赖。另请确保已安装中文字体。

```bash
sudo apt install build-essential clang zlib1g-dev pkg-config qtbase5-dev libx11-dev libxext-dev libxcb1-dev libxcb-shape0-dev fonts-noto-cjk
./build-linux.sh
./dist/oh-my-lulu
```

[构建脚本](build-linux.sh) 首次需要通过 NuGet 获取依赖，之后可加 `--no-restore` 复用缓存。脚本用 Native AOT 生成本机程序，只写构建产物，不安装软件或开启自启。不同发行版的系统库版本可能不同，建议在目标系统构建。

| 命令 | 用途 |
| --- | --- |
| `./build-linux.sh --verify` | 离屏运行共用的模型、动作、换肤、面板、提醒等测试，以及 Linux 配置和自启测试 |
| `./build-linux.sh --desktop-test` | 加跑独立 Xvfb 桌面测试，覆盖 100% 和 175% 缩放、任务栏隐藏、关闭与恢复、穿透、拖动、面板、日程、退出和再次启动 |
| `./build-linux.sh --package` | 根据本机架构在 `dist/` 生成 amd64 或 arm64 安装包（.deb）、便携包（.tar.gz）和各自的 SHA-256 校验文件，自动解包核对内容 |
| `./build-linux.sh --arch=arm64 --package` | 在 amd64 上交叉构建 ARM64 包。可执行文件单独放在 `dist/linux-arm64/`，保留本机版本 |

桌面测试另需 `python3 xvfb xauth xdotool x11-utils wmctrl xfwm4 dbus-daemon desktop-file-utils`，打包另需 `dpkg-dev desktop-file-utils tar gzip`。请在目标架构上运行 `--verify` 和 `--desktop-test`。测试使用独立用户目录和虚拟显示器，不会向当前桌面发送模拟输入。

在 amd64 上交叉构建时，需配置 Debian 的 arm64 多架构环境，安装 `g++-aarch64-linux-gnu binutils-aarch64-linux-gnu qemu-user`，并准备 arm64 版的 Qt 5、X11、XCB、zlib 和 libc 开发库。脚本通过 QEMU 检查版本并生成图标。切换目标架构后首次构建请省略 `--no-restore`。

若使用独立的 ARM64 根目录，先用 `export SYSROOT=/path/to/arm64` 指定路径。该目录需包含目标系统的头文件、库、GCC 工具链和 Qt 插件。打包前用 `dpkg-deb -R 运行库.deb "$SYSROOT/debian/包名"` 将每个直接依赖的运行库分别解包，供 `dpkg-shlibdeps` 读取目标架构的符号表。随后运行 `./build-linux.sh --arch=arm64 --package`。

### 构建 Windows 版

日常运行只需 `Lulu.exe`，不用带上源码或预览图。

在 Windows 上使用 PowerShell 和 .NET Framework 4.x 自带的 `csc.exe` 即可构建。已下载源码 ZIP 的开发者，在解压后的项目目录里执行最后两行即可。

```powershell
git clone https://github.com/cutelulu5/oh-my-lulu.git
Set-Location .\oh-my-lulu
.\build.ps1 -Verify
.\Lulu.exe
```

[build.ps1](build.ps1) 默认会覆盖根目录的 `Lulu.exe`，请先退出运行中的桌宠。只想检查新版本时，使用 `-StageOnly` 将可执行文件留在 `build` 目录。

| 命令 | 用途 |
| --- | --- |
| `.\build.ps1 -Verify -StageOnly` | 编译并检查模型、皮肤、步态、表情、透明度、互动调度、提醒逻辑和多屏布局 |
| `.\build.ps1 -DesktopTest -StageOnly` | 额外打开测试窗口，检查面板避让、拖动、旋转、滚动换肤、分区配色和保存、透明滑杆、日程编辑、提醒、互动预览和鼠标穿透 |
| `.\build.ps1 -Preview -StageOnly` | 重新生成角色和面板静态预览，以及动画导出工具 |
| `.\build.ps1 -InstallerTest` | 构建安装包，在独立目录和临时注册表键中验证安装、启动、更新及卸载，需要 NSIS |

桌面和安装测试需要交互式 Windows 会话，会短暂弹出测试窗口。测试不会改动个人偏好、日程或实际的 Windows 登录启动项。

### 打包 Windows 发行版

构建安装包还需要 [NSIS 3.13](https://nsis.sourceforge.io/Download)。安装到默认位置，或把便携版解压到 `build\nsis-3.13` 后，在项目根目录执行下列命令。若编译器放在其他位置，可以追加 `-MakeNSIS 'C:\Tools\nsis-3.13\Bin\makensis.exe'`，把路径换成本机实际位置。

```powershell
.\build.ps1 -Verify -Package
```

版本号取自 [Program.cs](Desktop/Program.cs)。[安装脚本](Installer/OhMyLulu.nsi) 把桌宠、许可证和卸载程序装到 `%LOCALAPPDATA%\Programs\Oh My Lulu`，无需管理员权限。打包不会覆盖根目录的桌宠，也不会自动上传。

发布时，在 GitHub 创建正式 Release，把 `dist\OhMyLulu-Setup.exe` 和 `dist\OhMyLulu-Setup.exe.sha256` 一起作为附件上传。请保留文件名，页面顶部的下载链接会指向最新正式版的同名附件。当前构建不会自动签名，Windows 可能会显示「未知发布者」。

<details>
<summary>源码结构和预览图导出</summary>

[Linux/](Linux/) 包含 Qt 绘制、窗口、托盘、日程界面及 X11 适配。[Desktop/](Desktop/) 包含共用逻辑和 Windows 客户端。[Model.cs](Desktop/Model.cs) 组装角色，[Raster.cs](Desktop/Raster.cs) 负责渲染，[Behavior.cs](Desktop/Behavior.cs) 和 [Motion.cs](Desktop/Motion.cs) 处理互动与动作。[Play.cs](Desktop/Play.cs) 负责挥手识别、击掌、贴贴和喂食动作。[PerchScene.cs](Desktop/PerchScene.cs) 和 [SnackScene.cs](Desktop/SnackScene.cs) 分别绘制趴窗和图标互动。[Stroll.cs](Desktop/Stroll.cs) 生成路线和步态，[Outfit.cs](Desktop/Outfit.cs) 与 [Accessories.cs](Desktop/Accessories.cs) 绘制服装和配饰，[WorkCheers.cs](Desktop/WorkCheers.cs) 管理鼓励语及间隔。[Panel.cs](Desktop/Panel.cs) 管理设置面板。日程的计时、编辑和展示分别在 [Reminders.cs](Desktop/Reminders.cs)、[PlannerForm.cs](Desktop/PlannerForm.cs) 和 [ReminderView.cs](Desktop/ReminderView.cs) 中。

[Preview/](Preview/) 中的角色图和动图由同一套模型和渲染器生成，日程界面使用示例数据。安装测试还会将安装窗口截图保存为 `build\test-setup.png`。

```powershell
.\build.ps1 -Preview -StageOnly
npm install --no-save --package-lock=false sharp@0.35.6
node Tests/encode.cjs --readme
```

Node.js 和 sharp 只用于导出动画。已用 Node.js 24 和 sharp 0.35.6 验证。`--readme` 输出四段适合网页的动图到 [Preview/web/](Preview/web/)。追加 `--walk` 只更新散步和鼓励演示，追加 `--play` 只更新玩耍演示。使用 `node Tests/encode.cjs --visits` 可单独生成趴窗和偷吃图标的本地演示 `build/Interactions.webp`。省略参数可在本地导出原有的无损动画。

</details>

欢迎提交 Issue 和 Pull Request。报告显示问题时，请附上系统版本、桌面环境、显示缩放比例、桌宠大小和复现步骤。修改交互或渲染后，建议运行对应的 [测试](Tests/)，并附上效果对比。

## 致谢

感谢 [水豚噜噜原项目](https://github.com/czy666chen/lulu) 的作者 **czy666chen** 提供噜噜的形象和动画素材。Oh My Lulu 在这些素材的基础上，为 Windows 和 Linux 桌面制作了可实时渲染的噜噜和噜妹。

## 许可证

项目代码沿用 [MIT License](LICENSE)，保留了原作者的版权声明。该许可仅适用于贡献者有权许可的部分。使用或再分发角色形象及相关素材前，请向相应权利人确认授权范围。
