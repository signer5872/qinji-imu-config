# 组合导航配置软件 · Linux 版

武汉秦冀智能科技有限公司 · 组合导航 IMU 安装参数配置与串口调试工具

Windows 版为 C# WinForms；本目录是同功能的 Linux 版，使用 **Avalonia 11 + .NET 8** 重写，界面、指令、协议解析与 Windows 版保持一致，支持 **x86_64** 与 **ARM64** 两种架构。

---

## 1. 交付物

| 文件 | 说明 |
| --- | --- |
| `dist-linux-x64/qinji-imu-config_1.0.0_amd64.deb` | Debian/Ubuntu x86_64 安装包（推荐） |
| `dist-linux-arm64/qinji-imu-config_1.0.0_arm64.deb` | Debian/Ubuntu ARM64 安装包 |
| `dist-linux-x64/qinji-imu-config` | x86_64 单文件可执行程序（免安装） |
| `dist-linux-arm64/qinji-imu-config` | ARM64 单文件可执行程序（免安装） |
| `QinjiImuLinux/` | 源码工程（Avalonia 11 / net8.0） |
| `build-deb.py` | .deb 打包脚本（可在 Windows 上交叉打包） |

单文件程序为自包含（self-contained），目标机器 **无需安装 .NET 运行时**。

---

## 2. 系统要求

- Debian 11/12、Ubuntu 20.04 及以上桌面版（X11 或 Wayland 均可）
- 架构：`amd64`（x86_64）或 `arm64`（aarch64）
- 运行库（deb 会自动安装）：`libx11-6`、`libice6`、`libsm6`、`libfontconfig1`、`libfreetype6`、`libxrandr2`、`libxi6`、`libxcursor1`、`libgl1`
- 中文显示建议安装：`fonts-noto-cjk`
- **不依赖 libicu**（已启用 InvariantGlobalization，避免不同发行版 ICU 版本不一致导致装不上）

---

## 3. 安装

### 3.1 用 deb 安装（推荐）

```bash
uname -m                     # 确认架构：x86_64 → amd64，aarch64 → arm64

sudo apt install ./qinji-imu-config_1.0.0_amd64.deb
```

`apt` 会自动补齐依赖。也可手动：

```bash
sudo dpkg -i qinji-imu-config_1.0.0_amd64.deb
sudo apt -f install
```

安装内容：

| 路径 | 说明 |
| --- | --- |
| `/usr/bin/qinji-imu-config` | 主程序（0755） |
| `/usr/share/applications/qinji-imu-config.desktop` | 应用菜单启动项 |
| `/usr/share/icons/hicolor/256x256/apps/qinji-imu-config.png` | 图标 |
| `/usr/share/doc/qinji-imu-config/copyright` | 版权说明 |

### 3.2 免安装运行

```bash
chmod +x qinji-imu-config
./qinji-imu-config
```

### 3.3 升级 / 卸载

```bash
sudo apt install --reinstall ./qinji-imu-config_1.0.0_amd64.deb   # 覆盖安装
sudo apt purge qinji-imu-config                                   # 卸载
```

---

## 4. 运行前准备

### 4.1 串口权限

普通用户默认无权访问 `/dev/ttyUSB*`，需加入 `dialout` 组：

```bash
sudo usermod -aG dialout $USER
```

重新登录（或重启）后生效；临时使用可 `sudo qinji-imu-config`。

程序会枚举以下设备，优先显示 `/dev/serial/by-id` 下的稳定名称（便于区分多个同型号 USB 转串口）：

- `/dev/ttyUSB*`、`/dev/ttyACM*`、`/dev/ttyAMA*`、`/dev/ttyS*`
- `/dev/serial/by-id/*`

### 4.2 本机网口 IP 配置

"日志下载"页修改本机 IP 需要 root 权限，程序内部使用：

- 查看网卡：`ip -o -4 addr show`
- 设置地址：`nmcli connection modify <连接名> ipv4.addresses <IP>/24 ipv4.method manual && nmcli connection up <连接名>`
- nmcli 不可用时回退：`ip addr add <IP>/24 dev <网卡>`

没有 `nmcli` 的系统请安装 `network-manager`，或直接用"手动填写 IP"兜底。

---

## 5. 功能一览

### 5.1 主界面

- **三维安装示意**：车辆/船两种载体，惯导主机按型号（7615 / 7683）加载网格模型，定位天线、定向天线、目标点、坐标轴 XYZ 实时联动；鼠标拖动旋转、滚轮缩放，支持复位/俯视/斜视。
- **安装参数**（四个区，修改后示意图实时更新）：
  1. 定向基线与载体坐标系夹角（安装方式下拉可自动填 0/90/180/270°）与定向基线长度（仅示意，不下发）
  2. 定位天线相对于惯导的位置 `leverarm gnss`
  3. 目标点相对于惯导的位置 `leverarm point`
  4. 惯导与载体坐标系夹角 `coordinate`（只能填 `x/y/z`，可带负号）
- **串口通信**：串口 + 波特率选择、连接/断开、自动读取设备信息、彩色通信日志（时间戳、清空）、手动指令输入。

### 5.2 惯导配置窗口（七个页签）

| 页签 | 功能 |
| --- | --- |
| 惯导状态 | 经纬高、定位状态、卫星数、时间、姿态等指标卡片，GPFPD 实时刷新 |
| 串口配置 | com1~com4 波特率与工作模式；各串口输出协议与频率 |
| 惯导配置 | navmode 各项（精细对准/粗对准/动态对准/GNSS）、sysmode 三开关（sdcard / saverawimu / savetestbin）、软重启、恢复出厂 |
| 网口配置 | 本机 IP/掩码/网关、UDP 开关与目标 IP/端口/本机端口、网口输出协议与频率 |
| CAN 配置 | CAN 开关、波特率（250k/500k）、起始 ID，can02~can17 两列输出与频率 |
| 日志下载 | 本机网卡配置、从 `http://<惯导IP>/` 读取日志列表并下载（带进度与速率） |
| 固件升级 | 选择固件、校验设备是否接在 **com1**、Ymodem 升级、进度与日志 |

串口/惯导/网口/CAN 四个页签底部均有 **确定** 按钮，发送 `$cmd,save,config*ff` 保存到设备。

### 5.3 轨迹窗口

- 底图：高德瓦片（内部 WGS84→GCJ02）与 Bing 瓦片（直接 WGS84），支持缩放、拖拽
- 轨迹按定位质量/差分状态着色，支持点选气泡查看时间、经纬度、高程、速度等
- 实时跟随、倍速回放、清除轨迹、导入/导出 CSV

---

## 6. 常用设备指令

| 用途 | 指令 |
| --- | --- |
| 保存配置 | `$cmd,save,config*ff` |
| 读取串口配置 | `$cmd,get,com*ff` |
| 读取输出配置 | `$cmd,get,output*ff` |
| 读取惯导模式 | `$cmd,get,navmode*ff` |
| 读取系统模式 | `$cmd,get,sysmode*ff` |
| 读取网口参数 | `$cmd,get,netpara*ff` |
| 读取 CAN 配置 | `$cmd,get,can*ff` |
| 串口输出 | `$cmd,output,comX,协议,周期*ff` |
| 网口输出 | `$cmd,output,udp,协议,周期*ff` |
| CAN 输出 | `$cmd,set,can,protocol,canNN,周期*ff` |
| 设置串口 | `$cmd,set,port,comX,波特率,none,8,1,模式*ff` |
| 软重启 | `$cmd,restart*ff` |
| 恢复出厂 | `$cmd,factory,reset*ff` |

周期与频率换算：`1Hz→1`、`5Hz→0.2`、`10Hz→0.1`、`20Hz→0.05`、`50Hz→0.02`、`100Hz→0.01`、`200Hz→0.005`，`0` 表示关闭。

---

## 7. 从源码构建

需要 .NET 8 SDK（Windows / Linux 均可交叉编译）：

```bash
cd linux

# x86_64
dotnet publish QinjiImuLinux/QinjiImuLinux.csproj -c Release -r linux-x64 \
  --self-contained true -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true \
  -o dist-linux-x64

# ARM64
dotnet publish QinjiImuLinux/QinjiImuLinux.csproj -c Release -r linux-arm64 \
  --self-contained true -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true \
  -o dist-linux-arm64
```

发布后删除同目录下的 `*.pdb` 即可。

---

## 8. 打包 .deb

`build-deb.py` 直接生成符合规范的 ar 归档（`debian-binary` + `control.tar.gz` + `data.tar.gz`），无需在 Linux 上执行 `dpkg-deb`：

```bash
cd linux

python build-deb.py --binary dist-linux-x64/qinji-imu-config \
  --arch amd64 --out dist-linux-x64/qinji-imu-config_1.0.0_amd64.deb

python build-deb.py --binary dist-linux-arm64/qinji-imu-config \
  --arch arm64 --out dist-linux-arm64/qinji-imu-config_1.0.0_arm64.deb
```

可修改的字段集中在脚本顶部：`PACKAGE`、`MAINTAINER`、`DESCRIPTION`、`DEPENDS`、`RECOMMENDS`，以及 `--version` 参数。

打包内容：

```
usr/bin/qinji-imu-config                       0755
usr/share/applications/qinji-imu-config.desktop 0644
usr/share/icons/hicolor/256x256/apps/qinji-imu-config.png
usr/share/doc/qinji-imu-config/copyright
```

---

## 9. 目录结构

```
linux/
├─ QinjiImuLinux/
│  ├─ Program.cs / App.axaml(.cs) / MainWindow.cs      程序入口与主窗口
│  ├─ AppTheme.cs                                      颜色、字号、绘制辅助
│  ├─ ConfigData.cs                                    安装参数数据模型
│  ├─ Assets/                                          app.ico、三维网格(*.bin)
│  ├─ Services/
│  │  ├─ Protocol.cs / AdvancedProtocol.cs / TraceProtocol.cs   指令构造与解析
│  │  ├─ SerialService.cs                              串口收发（Linux 设备枚举）
│  │  └─ YmodemUploader.cs                             固件升级
│  └─ Controls/
│     ├─ DeviceConfigForm.cs + 7 个 *Page.cs           惯导配置窗口
│     ├─ SceneView.cs                                  三维安装示意
│     ├─ TraceForm.cs / MapTileView.cs                 轨迹与地图
│     └─ RButton/RComboBox/NumberBox/TextInput/...     自绘控件
├─ build-deb.py
├─ dist-linux-x64/
└─ dist-linux-arm64/
```

---

## 10. 常见问题

**Q1：`apt install` 报"但无法安装它 / 依赖关系不满足"**
先确认架构：`uname -m` 为 `x86_64` 必须用 `amd64` 包，`aarch64` 用 `arm64` 包。旧版本包依赖 `libicu7x`，不同发行版版本号不一致会装不上；当前版本已取消该依赖，请使用最新发布的 deb。

**Q2：中文显示成方块**
安装中文字体后重启程序：

```bash
sudo apt install fonts-noto-cjk
```

**Q3：串口列表为空**
检查设备是否识别：`dmesg | tail`、`ls /dev/ttyUSB*`；确认当前用户在 `dialout` 组（`groups`），必要时 `sudo qinji-imu-config`。

**Q4：界面能开但窗口空白 / 启动即退出**
多为缺少图形运行库或没有桌面会话。确认在图形界面下运行；远程可用 `ssh -X` 或 VNC。查看错误输出可临时执行 `qinji-imu-config 2>&1 | tail -30`。

**Q5：固件升级失败**
升级必须使用设备的 **com1**（串口配置页里把 com1 的波特率设为 115200、模式 log），且升级期间不要占用该串口。

**Q6：日志下载很慢或中断**
日志通过设备网页 `http://<惯导IP>/file/<文件名>` 下载，程序对单次读取设置了 20 秒超时。若设备网络不稳定，先用浏览器访问同一地址验证连通性。

---

## 11. 与 Windows 版的差异

- 串口枚举：从 `COMx` 改为 `/dev/ttyUSB*` 等设备节点
- 本机 IP 配置：从 `netsh` 改为 `nmcli` / `ip`
- 文件选择框：使用系统原生（GTK/Portal）对话框
- 其余界面、指令、协议解析、三维示意与轨迹显示逻辑与 Windows 版一致

> 版本：V1.0.0
