# 联网与安全

本页逐项说明 Campfire 的联网行为：连接的对象、发生的时机、传输的内容、能否关闭，以及每一项为何不会危及你的电脑与账号。文中的每一条陈述均可在源代码中核对，对应位置见[自行核对](#自行核对)。

## 设计原则

以下原则由代码保证，并作为长期不变的设计约束：

1. **远程内容无法控制本机。** Campfire 自服务器接收的仅为文字、版本号与列表数据，例如公告、更新说明与联机大厅的房间列表。这些内容无法更改任何设置，无法执行命令，无法指定本机路径，亦无法启动任何程序。
2. **Campfire 自身仅下载并运行两类程序，且均经校验。**
   - **Campfire 自身的更新**：须带有 Campfire 发布密钥的数字签名，且文件的实际版本须与声明一致，否则不予安装。
   - **联机组件**：每个文件的 SHA-256 均固定于程序之中，任何一个字节的差异都会导致其被丢弃。

   模组同步会将模组文件写入所选版本的模组文件夹。这些文件由游戏加载，Campfire 本身不运行它们，且仅在你确认后写入，详见[模组同步](#模组同步)。
3. **无需管理员权限。** Campfire 以普通权限运行，不安装驱动，不创建虚拟网卡，不写入系统目录。
4. **不触及账号。** Campfire 不读取、不保存、不上传任何登录凭据。
5. **启动器修复完全离线。** 修复仅在本机修改文件，不联网，也不为启动器添加任何联网行为。
6. **源码构建不连接 Campfire 服务。** 服务地址仅在正式版构建时写入。自行构建的版本不具备更新检查、公告、使用统计、联机大厅、在线地图、CurseForge 模组查询、中转服务器列表更新、建议与反馈及提交节点，邀请码联机不受影响。

## 联网清单

| 功能 | 连接对象 | 时机 | 能否关闭 |
| --- | --- | --- | --- |
| 检查更新与公告 | Campfire 服务 | 启动时，此后每隔数小时 | 可在 设置 › 常规 中关闭 |
| 下载更新 | Campfire 服务提供的 HTTPS 地址 | 发现新版本时 | 随更新检查一并关闭 |
| 使用统计 | Campfire 服务 | 授权后每日至多一次 | 默认不发送，授权后亦可随时关闭 |
| 联机大厅 | Campfire 服务 | 浏览大厅或公开房间时 | 不使用即不连接 |
| 在线地图 | Campfire 服务、CurseForge 文件服务器 | 浏览地图或下载地图时 | 不使用即不连接 |
| 建议与反馈 | Campfire 服务 | 仅在点击 **提交** 时 | 不使用即不连接 |
| 提交节点 | 所填写的节点、Campfire 服务 | 仅在点击 **测试并提交** 时 | 不使用即不连接 |
| 下载联机组件 | Gitee、GitHub 及两个 GitHub 下载加速服务 | 首次联机时 | 不使用多人联机即不下载 |
| 多人联机 | 联机节点与房间内的其他玩家 | 房间开启期间 | 节点、中转与隐藏 IP 均可配置 |
| 中转服务器测速 | 已启用的内置联机节点 | 联机组件已下载时，启动后及此后每半小时；打开联机设置或点击测试时 | 不使用多人联机即不进行 |
| 中转服务器列表 | Campfire 服务 | 联机组件已下载时，与测速一同进行，至多每 6 小时一次 | 不使用多人联机即不获取 |
| 皮肤头像 | Mojang 官方服务 | 房间内有正版玩家时 | 可在 联机设置 › 隐私 中关闭 |
| 模组同步 | Modrinth、Campfire 服务、CurseForge 文件服务器、房间内的房主 | 在模组同步页面开始同步时 | 不使用即不连接；房主可随时关闭模组同步与模组下载 |
| 语音 | Modrinth、房间内的其他玩家 | 房主开启语音时，或玩家安装语音模组时 | 默认关闭，房主可在房间页面随时关闭 |
| 模组更新 | Modrinth | 在模组检查页面点击 **检查更新** 或 **更新** 时 | 不使用即不连接 |
| 游戏内组件的名称映射表 | Mojang 官方服务及其国内镜像 | 房主运行需要映射表的游戏版本时 | 不使用多人联机即不下载 |
| 打开网页 | 系统浏览器 | 仅在点击链接或按钮时 | — |

除上表所列之外，Campfire 不存在其他联网行为。

## Campfire 服务

正式版连接 `https://api.mccampfire.top`，该服务由 Cloudflare 提供服务与安全防护。所有请求均经 HTTPS 加密，并以 `Campfire/版本号` 作为客户端标识。

### 更新与公告

- **发送**：不发送任何内容，也不携带任何设备标识，所有用户获得的内容完全相同。
- **接收**：最新版本号、更新说明、下载地址与签名地址、公告文字，以及检查间隔。
- **约束**：
  - 公告仅能呈现文字。公告按钮只能打开 `https://` 网页，且仅在用户点击时打开，不能启动程序。
  - 检查间隔被限定在 1 小时至 7 天之间。
  - 服务器无法借此更改任何设置。

### 更新

1. 下载新版本及其签名后，Campfire 以程序内置的公钥校验签名，并核对文件的实际版本号，以防旧版本被冒充为新版本。
2. 校验通过后，Campfire 征得同意，再替换程序文件并重新启动。
3. 未通过校验的文件将被直接丢弃。

因此，即便服务器或下载镜像为他人所控制，也无法令 Campfire 安装经过篡改的程序。

::: info 关于必须更新
当旧版本存在严重问题时，服务器可将新版本标记为必须更新。只有在签名正确的新版本**确已下载并通过校验**后，Campfire 才会要求更新后再继续使用。若下载或校验失败，Campfire 照常可用，任何服务器消息都无法阻止它启动。
:::

### 使用统计

仅在授权后发送，每日至多一次，内容仅限：

- 随机生成的统计标识，与联机所用的设备标识无关，可随时重置；
- 软件版本、Windows 版本与系统位数、.NET Framework 版本及界面语言；
- 各项功能的使用次数，例如创建房间与加入房间。

统计不包含 IP 地址、游戏账号与 UUID、玩家名称、房间与邀请码、文件路径、硬件序列号及网卡地址。服务器依据网络来源推断大致的国家与省份，不保存 IP 地址。下一次发送的完整内容可在 **设置 › 常规 › 查看发送内容** 中查看。详见[更新与隐私](./updates-privacy#使用统计)。

### 联机大厅

- **浏览**：仅获取房间列表，不发送任何内容。
- **公开房间**：发送房间名称、标签、房主名称、游戏版本、世界名称、人数、是否提供语音、邀请码、可选的房间密码与图标，以及一个大厅专用的随机编号。该编号与设备标识、统计标识均无关联。房间开启期间每隔数分钟更新一次人数，房间关闭时随即撤下。
- **加入**：向服务器领取该房间的邀请码；设有密码的房间会一并提交所输入的密码。
- **举报**：仅发送房间编号与举报原因。

服务器仅保存房间密码的摘要，不保存原文；IP 地址仅以加盐摘要的形式保存，用于限制发布频率与处理违规。大致省份可选择不予显示。取消公开或关闭房间后，房间即刻自大厅移除，相关记录于一天内删除。

大厅中的房间由其他玩家公开。加入陌生玩家的房间，与加入任何陌生的 Minecraft 服务器无异。

### 在线地图

- 浏览与搜索时，Campfire 服务代为查询 CurseForge 的地图目录，仅传送搜索词与筛选条件。
- 地图文件与预览图仅从 CurseForge 的文件服务器 `forgecdn.net` 下载，其余地址一概拒绝，下载完成后以 SHA-1 校验。
- 地图属于存档数据而非程序。导入时仅解压至所选的存档文件夹，任何试图写入该文件夹之外的文件都会被拒绝。

### 中转服务器列表

- **发送**：不发送任何内容，所有用户获得的列表相同。
- **接收**：经开发者审核的联机节点的编号、地址、提供者名称、地区与线路，以及是否限速。
- **约束**：
  - 列表中的地址仅作为联机节点使用，格式不符的条目会被忽略。
  - 列表保存于本机。无法连接服务时沿用上次的列表；从未获取成功时，使用程序内置的列表。
  - 各节点仍可在 联机设置 › 中转服务器 中逐一停用，亦可仅使用自行填写的节点。

### 建议与反馈

仅在点击 **提交** 时发送：反馈类型、填写的内容、一项联系方式（QQ 号、邮箱或手机号），以及 Campfire 版本、Windows 版本与界面语言。

服务器依据网络来源推断大致的国家与省份；IP 地址仅以加盐摘要的形式保存，用于限制提交频率。联系方式仅在管理后台显示，不会公开。反馈记录保存至开发者删除。

### 提交节点

1. 点击 **测试并提交** 后，Campfire 先从本机连接所填写的节点并测得延迟，方式与中转服务器测速相同。
2. 测试通过后，向服务发送节点地址、名称、地区与线路、带宽、说明，以及一项联系方式（QQ 号或手机号）。IP 地址的处理与建议与反馈相同。
3. 审核通过后，节点地址、名称、地区与线路将出现在所有用户的中转服务器列表中；联系方式、带宽与说明仅开发者可见。

## 多人联机

### 联机组件

多人联机以开源网络组件 EasyTier 2.6.4 为基础。首次联机时，Campfire 依次探测以下地址，并选择最快者下载：

- `gitee.com`、`github.com`：官方发布页；
- `ghfast.top`、`gh-proxy.com`：GitHub 下载加速服务。

三个文件的 SHA-256 均写定于 Campfire 的代码之中，与官方发布完全一致。无论来自哪一地址，内容不符的文件既不会被保存，也不会被运行。加速服务仅能获知你的 IP 地址以及你正在下载该组件。

联机组件以普通权限运行，不安装虚拟网卡，也不为其他网络转发流量。房主仅向房间开放游戏与房间服务所需的端口；开启语音后，另开放房主游戏中语音服务所用的一个 UDP 端口。加入者不开放任何端口，房间内的玩家无法借此访问你电脑上的其他服务。

### 节点与连接

- **联机节点**用于帮助同一房间的玩家互相发现。内置公共节点为 EasyTier 社区节点 `225284.xyz`、`easytier.weiai.org.cn`、`et.basd1.de`、`et.sumnight.top`、`et.chinokou.cn`、`et-public.lctn.top`、`et.南梁.com`、`etnode.zkitefly.eu.org`，以及一个以 IP 地址接入的重庆移动节点。各节点可在 联机设置 › 中转服务器 中逐一启用或停用，亦可仅使用自行填写的节点。正式版会以 Campfire 服务提供的[中转服务器列表](#中转服务器列表)取代内置列表。
- **测速**：Campfire 以一个名称随机、不接受任何连接的临时网络逐一连接内置节点，以测得往返延迟，测完即断开。测速不传输任何游戏数据，节点运营方仅能获知你的 IP 地址与连接时间。标题栏的指示灯据此显示节点状态。
- **自动挑选中转服务器**：开启后，创建或加入房间时不连接最近一小时内测速无法连接的内置节点，其余节点按延迟从低到高排列；没有测速结果或全部无法连接时，照常连接全部已启用的节点。此项只使用已有的测速结果，不产生额外的连接。
- Campfire 优先在玩家之间建立直连。为此，联机组件可能向公共 STUN 服务探测网络类型，并可能通过 UPnP 在路由器上建立临时的端口映射。
- 仅在允许中转且直连失败时，游戏数据才会经中转节点传输。
- 游戏数据在玩家之间加密传输，节点无法读取。节点运营方可获知你的 IP 地址与连接时间。
- 开启 **隐藏我的 IP 地址** 后，全部数据均经中转节点传输，其他玩家无从得知你的 IP 地址，但中转节点的运营方仍可获知。
- **日志**：Campfire 写入本机联机日志的公网 IP 地址只保留前两段，例如 `120.231.*.*`，局域网与虚拟网络地址不受影响。

相关选项见[网络与隐私](./network)。

### 房间内共享的信息

房间内的其他玩家可以看到你的玩家名称、设备标识，以及你是否使用正版账号；在开启相应选项时，还可看到你的正版 UUID 与 Campfire 版本。设备标识为随机生成，可随时重置。加入房间后，你到房主的延迟、连接方式是直连还是中转，以及丢包率，也会随心跳发给房主，并显示在房间内所有玩家的列表中。

房主开启 **白名单** 后，不在白名单中的设备与游戏内玩家名称会被房间拒绝。白名单只保存在房主本机的数据目录中，不会上传。

作为房主时，若开启模组同步，房间内的玩家还可看到你的游戏版本、模组加载器，以及模组文件夹中各模组的文件名、名称、版本、SHA-1 与 CurseForge 指纹。模组同步可在联机设置中以 **允许玩家同步我的模组** 设定，亦可在房间页面随时开启或关闭，关闭后立即生效。

### 皮肤头像

开启 **显示正版玩家的皮肤头像** 后，Campfire 以玩家的 UUID 向 `sessionserver.mojang.com` 查询皮肤，并从 `textures.minecraft.net` 下载皮肤图片。关闭后不再查询。

### 游戏内组件

Campfire 会将一个小型 Java 组件附加到**房主本机**正在运行的游戏，用于自动对局域网开放、呈现欢迎消息与 Tab 信息。该组件不联网，不启动程序，也不加载任何外部代码。

1.14.4 至 1.21.11 的游戏需要 Mojang 官方的名称映射表。映射表自 `piston-data.mojang.com` 下载，无法连接时改由国内镜像 `bmclapi2.bangbang93.com` 提供，并以游戏自带版本文件中的 SHA-1 校验。映射表仅为名称对照文本，并非程序。

### 模组同步

加入房间后，Campfire 向房主请求其模组列表，并与本机所选版本比对。比对仅读取本机文件，不联网。开始同步后：

- **官方源**：先以房主列出的 SHA-1 向 `api.modrinth.com` 查询，Modrinth 未收录的再将房主列出的 CurseForge 指纹发送至 Campfire 服务，由其代为查询 CurseForge。仅接受 `cdn.modrinth.com` 与 `forgecdn.net` 的 HTTPS 下载地址，且只采用与房主完全相同的文件。两项查询均仅发送文件哈希或指纹。
- **房主**：官方源未收录或作者不允许第三方下载的文件，可经联机网络自房主处获取。获取前 Campfire 会告知文件数量并征得同意。房主仅能按列表中的 SHA-1 提供文件，玩家无法借此读取房主模组文件夹以外的任何文件；房主可在联机设置中关闭 **允许玩家从我这里下载模组**。
- **校验**：无论来自哪一来源，文件的大小与 SHA-1 均须与房主所列一致，否则即被丢弃。全部文件下载并校验完毕后，才会改动模组文件夹。
- **写入范围**：仅写入所选版本的模组文件夹，文件名不得包含路径。被替换或移除的模组移至 Campfire 数据目录中的备份文件夹，不会被删除。下载的文件缓存 14 天。

模组是随游戏运行的程序。自房主处获取模组，与接受房主发送的整合包无异，请仅在信任房主时使用。

### 语音

语音由开源模组 Simple Voice Chat 提供，Campfire 负责安装该模组并使其语音数据经联机网络传输。

- **房主开启语音**：若房主游戏的模组文件夹中没有该模组，Campfire 向 `api.modrinth.com` 查询适用于该游戏版本与模组加载器的最新正式版，仅自 `cdn.modrinth.com` 下载并以 SHA-1 校验；已停用的同一模组会被重新启用。若该模组的客户端设置关闭了单人与局域网世界中的语音，Campfire 会将其重新开启。新装的模组在游戏重新启动后生效。
- **端口**：仅当房主游戏的语音服务正在运行时，房主才向房间开放其所用的 UDP 端口。该端口取自游戏日志，并核对确由该游戏占用；关闭语音后立即撤销。
- **玩家安装模组**：玩家点击 **安装语音模组** 并确认后，Campfire 优先下载与房主完全相同的文件，Modrinth 未收录时改为适用于该游戏版本的最新正式版。文件仅写入与房主游戏版本及加载器相同的本机版本的模组文件夹。
- **语音数据**：语音数据由模组在玩家与房主之间传输，并经联机网络加密，Campfire 不读取、不保存任何语音内容。

## 模组检查与崩溃分析

- **模组检查**：读取所选版本模组文件夹中各模组自带的说明文件，比对前置、不兼容与重复的模组，全程只读本机文件，不联网。
- **检查更新**：点击后，以各模组文件的 SHA-1、该版本的游戏版本与模组加载器向 `api.modrinth.com` 查询，只发送这三项。Modrinth 未收录的文件不会被检查。
- **更新**：确认后，新文件仅自 `cdn.modrinth.com` 的 HTTPS 地址下载，大小与 SHA-1 须与 Modrinth 所列一致，否则即被丢弃。校验通过后才放入模组文件夹，旧文件移至 Campfire 数据目录中的备份文件夹，不会被删除。游戏正在运行时不会更新。
- **崩溃分析**：只读取本机的崩溃报告、游戏日志与 Java 错误报告，不联网，不上传任何文件。**复制结果** 会将分析结果复制到剪贴板，其中的 Windows 用户名与游戏账号名称会被替换。

## Android 版

Android 版遵循上述设计原则，以 `Campfire-Android/版本号` 作为客户端标识。它的联网行为如下，除此之外不存在其他联网行为：

| 功能 | 连接对象 | 时机 | 能否关闭 |
| --- | --- | --- | --- |
| 公告 | Campfire 服务 | 启动时，此后每隔 6 小时 | 可在设置中关闭 **接收公告** |
| 检查更新 | Campfire 服务 | 启动时，或在设置中点击 **检测更新** 时 | 默认关闭 |
| 联机大厅 | Campfire 服务 | 浏览大厅、加入或举报房间时，以及房间公开至大厅期间 | 不使用即不连接；房间关闭后自动从大厅移除 |
| 使用统计 | Campfire 服务 | 授权后每天至多一次 | 默认不发送，授权后可随时在应用设置中关闭 |
| 皮肤头像 | Mojang 官方服务 | 房间内有正版玩家时 | 可在 设置 › 隐私 中关闭 |
| 多人联机 | 联机节点与房间内的其他玩家 | 房间开启期间 | 节点与中转均可配置 |
| 节点测速 | 内置联机节点 | 开启自动选择节点时于启动后进行；打开节点页面、点击测试或运行联机诊断时 | 关闭自动选择节点后，启动时不再进行 |
| 语音 | Modrinth | 房主开启语音并安装语音模组时 | 默认关闭 |
| 打开网页 | 系统浏览器 | 仅在点击链接或按钮时 | — |

- **更新**： Android 版只读取版本号、更新说明与下载地址。点击下载后由系统浏览器打开 HTTPS 下载地址，应用自身不下载、不安装任何程序。
- **联机组件**：随安装包一同提供，不另行下载。两个原生库的 SHA-256 记录于 `src/android/easytier/prebuilt.txt`，构建时逐一校验。
- **语音模组**：仅自 `cdn.modrinth.com` 的 HTTPS 地址下载，SHA-1 须与 Modrinth 所列一致，随后写入你所授权的游戏文件夹中的模组文件夹。
- **游戏文件夹**：仅在你通过系统文件选择器授权后读写，范围限于所授权的文件夹。
- **使用统计**：内容为随机统计标识（与联机及大厅使用的标识无关）、应用版本、 Android 版本、处理器架构、界面语言与功能使用次数（启动、创建房间、加入房间、公开到大厅、从大厅加入）。大致地区由服务器依据网络来源推断，不留存 IP 地址。在 应用设置 › 隐私 中可查看下一次发送的完整内容，或重置统计标识。
- **公开到大厅**：发送房间名称、介绍、标签、房主名称、人数、游戏版本、世界名称、是否提供语音与邀请码。邀请码只在其他玩家点击加入时由服务发放；设置了密码时，服务仅保存密码的哈希值。
- **皮肤头像**：仅以正版玩家的 UUID 向 `sessionserver.mojang.com` 查询，皮肤仅自 `textures.minecraft.net` 下载，在本机缓存一天。
- **不具备的功能**： Android 版没有在线地图、模组同步与游戏内组件，不发送也不下载相应内容。
- **源码构建**：未传入服务地址的构建不连接 Campfire 服务，公告、更新检查、使用统计与联机大厅均不出现，邀请码联机不受影响。

## 风险边界

即便某一方为他人所控制，其影响亦有明确的边界：

| 受控的一方 | 影响范围 | 无法做到 |
| --- | --- | --- |
| Campfire 服务 | 显示不实的公告文字与网页链接；篡改大厅列表与地图目录；向中转服务器列表加入其他节点；提示一个无法安装的“更新” | 安装或运行任何程序；更改你的设置；读取你的文件 |
| 下载镜像或加速服务 | 致使下载失败 | 替换更新或联机组件，签名与哈希校验会将其拒绝 |
| 联机节点或中转节点 | 获知你的 IP 地址与连接时间；致使连接失败 | 读取游戏数据；访问房主游戏以外的端口 |
| 房间内的其他玩家 | 与常规 Minecraft 联机相同的游戏内互动 | 访问你电脑上的其他服务与文件 |
| 房主（模组同步） | 提供含恶意代码的模组，经你确认后由游戏运行 | 未经你确认写入文件；写入模组文件夹以外的位置；读取你的文件 |

## 隐私选项

- **仅使用启动器修复**：修复功能本身不联网；亦可在 **设置 › 常规** 中关闭 **启动时检查更新与公告**。
- **不发送使用统计**：在首次询问时拒绝，或在 **设置 › 常规** 中关闭 **发送匿名使用统计**。
- **联机时保护隐私**：在联机设置中开启 **隐藏我的 IP 地址**，关闭 **显示正版玩家的皮肤头像** 与 **向其他玩家显示软件版本**，作为房主时关闭 **允许玩家同步我的模组**，或仅使用自建节点。
- **完全不连接 Campfire 服务**：[从源代码构建](https://github.com/Xocio/Campfire#从源码构建)。

## 自行核对

| 内容 | 源代码 |
| --- | --- |
| 服务地址仅在正式版构建时写入 | [OnlineService.cs](https://github.com/Xocio/Campfire/blob/main/src/Campfire/Online/OnlineService.cs) 中的 `ReadServiceUrl` |
| 服务器下发内容的全部字段 | [OnlineService.cs](https://github.com/Xocio/Campfire/blob/main/src/Campfire/Online/OnlineService.cs) 中的 `Parse` |
| 更新的签名与版本校验 | [Updater.cs](https://github.com/Xocio/Campfire/blob/main/src/Campfire/Online/Updater.cs) 中的 `Verify` |
| 必须更新仅在签名正确时生效 | [OnlineFlow.cs](https://github.com/Xocio/Campfire/blob/main/src/Campfire/Online/OnlineFlow.cs) 中的 `OfferUpdateAsync` |
| 使用统计的内容与授权检查 | [Telemetry.cs](https://github.com/Xocio/Campfire/blob/main/src/Campfire/Online/Telemetry.cs) |
| 联机组件的固定哈希与下载地址 | [EasyTierPackage.cs](https://github.com/Xocio/Campfire/blob/main/src/Campfire/Link/Runtime/EasyTierPackage.cs) |
| 联机组件的配置 | [EasyTierConfig.cs](https://github.com/Xocio/Campfire/blob/main/src/Campfire/Link/Runtime/EasyTierConfig.cs) |
| 内置公共节点 | [PublicNodes.cs](https://github.com/Xocio/Campfire/blob/main/src/Campfire/Link/PublicNodes.cs) |
| 中转服务器列表的获取与校验 | [PublicNodes.cs](https://github.com/Xocio/Campfire/blob/main/src/Campfire/Link/PublicNodes.cs) 中的 `RefreshListAsync`、`ParseList` |
| 建议与反馈、提交节点发送的字段 | [Submissions.cs](https://github.com/Xocio/Campfire/blob/main/src/Campfire/Online/Submissions.cs) |
| 节点测速 | [NodeProbe.cs](https://github.com/Xocio/Campfire/blob/main/src/Campfire/Link/Runtime/NodeProbe.cs) |
| 联机大厅发送的字段 | [LobbyClient.cs](https://github.com/Xocio/Campfire/blob/main/src/Campfire/Link/Lobby/LobbyClient.cs) |
| 地图下载地址限制与解压保护 | [MapImages.cs](https://github.com/Xocio/Campfire/blob/main/src/Campfire/Worlds/MapImages.cs)、`MapDownloader.cs`、`WorldImporter.cs` |
| 模组列表与文件提供范围 | [ModHost.cs](https://github.com/Xocio/Campfire/blob/main/src/Campfire/Mods/ModHost.cs)、[RoomServer.cs](https://github.com/Xocio/Campfire/blob/main/src/Campfire/Link/Room/RoomServer.cs) |
| 模组下载地址限制与校验 | [ModrinthLookup.cs](https://github.com/Xocio/Campfire/blob/main/src/Campfire/Mods/ModrinthLookup.cs)、`CurseForgeLookup.cs`、`ModSync.cs` |
| 模组更新的查询与替换 | [ModUpdates.cs](https://github.com/Xocio/Campfire/blob/main/src/Campfire/Mods/ModUpdates.cs) |
| 崩溃分析读取的文件 | [CrashSources.cs](https://github.com/Xocio/Campfire/blob/main/src/Campfire/Crash/CrashSources.cs) |
| 游戏内 Java 组件 | [java-agent](https://github.com/Xocio/Campfire/tree/main/src/java-agent/src) |
| Android 版的服务地址、更新与公告 | [UpdateChecker.kt](https://github.com/Xocio/Campfire/blob/main/src/android/app/src/main/java/top/mccampfire/app/data/UpdateChecker.kt)、`Notices.kt` |
| Android 版的联机大厅 | [LobbyClient.kt](https://github.com/Xocio/Campfire/blob/main/src/android/core/src/main/kotlin/top/mccampfire/core/lobby/LobbyClient.kt) |
| Android 版的语音模组下载 | [VoiceMod.kt](https://github.com/Xocio/Campfire/blob/main/src/android/app/src/main/java/top/mccampfire/app/game/VoiceMod.kt) |
| Android 版联机组件的哈希校验 | [build.gradle.kts](https://github.com/Xocio/Campfire/blob/main/src/android/easytier/build.gradle.kts) |
| Android 版的使用统计 | [Telemetry.kt](https://github.com/Xocio/Campfire/blob/main/src/android/app/src/main/java/top/mccampfire/app/data/Telemetry.kt) |
| Android 版的大厅公开 | [LobbyPublisher.kt](https://github.com/Xocio/Campfire/blob/main/src/android/app/src/main/java/top/mccampfire/app/lobby/LobbyPublisher.kt) |
| Android 版的皮肤头像 | [PlayerHeads.kt](https://github.com/Xocio/Campfire/blob/main/src/android/app/src/main/java/top/mccampfire/app/link/PlayerHeads.kt) |

如发现与本页不符的行为，或任何安全问题，请提交至 [Issues](https://github.com/Xocio/Campfire/issues)。
