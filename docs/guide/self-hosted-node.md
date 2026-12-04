# 搭建联机节点

人人为我，我为人人。Campfire 的内置节点均由社区成员无偿提供。拥有公网 IP 的服务器或电脑，可以自行搭建一个联机节点，供自己与好友使用；节点长期稳定时，也可以分享给更多玩家。

节点完全由你自行运行与管理，Campfire 不会把任何电脑自动变为节点。

## 节点的作用

联机节点帮助同一房间的玩家互相发现；玩家之间无法直连时，游戏数据经节点中转。游戏数据在玩家之间加密传输，节点无法读取其内容。

## 准备

| 项目 | 要求 |
| --- | --- |
| 设备 | 长期开机的云服务器、家用服务器或电脑，推荐使用云服务器 |
| 网络 | 公网 IPv4 地址，或可从外网连接的 IPv6 地址。手机热点、校园网与公司网络通常不具备 |
| 端口 | 一个可从外网访问的端口，本页以 TCP 与 UDP 的 11010 为例 |

使用家用宽带时，运营商须分配公网 IP，并在路由器中将该端口转发到运行节点的设备。

::: warning 运行前请了解
- 连接到节点的玩家可以获知节点的 IP 地址。以家用宽带搭建时，暴露的是家中的公网 IP。
- 公开的节点可能遭受扫描或流量攻击。
- 中转会持续占用上传带宽与流量。部分运营商会对长时间大量上传的家庭宽带限速，甚至暂停服务；按流量计费的云服务器请设置限速，并留意费用。
:::

## 下载

节点使用开源网络组件 EasyTier，建议选用与 Campfire 相同的 2.6.4 版本。发布页位于 [GitHub](https://github.com/EasyTier/EasyTier/releases/tag/v2.6.4) 与 [Gitee](https://gitee.com/easytier/EasyTier/releases)，请按系统选择文件：

| 系统 | 文件 |
| --- | --- |
| Linux x86_64 | `easytier-linux-x86_64-v2.6.4.zip` |
| Linux ARM64 | `easytier-linux-aarch64-v2.6.4.zip` |
| Windows x64 | `easytier-windows-x86_64-v2.6.4.zip` |

## 在 Linux 上运行

以下命令以 x86_64 为例，ARM64 设备请将文件名中的 `x86_64` 替换为 `aarch64`。

1. 下载并解压。中国大陆的服务器可将地址替换为 Gitee 的 `https://gitee.com/easytier/EasyTier/releases/download/v2.6.4/easytier-linux-x86_64-v2.6.4.zip`。

   ```bash
   curl -LO https://github.com/EasyTier/EasyTier/releases/download/v2.6.4/easytier-linux-x86_64-v2.6.4.zip
   unzip easytier-linux-x86_64-v2.6.4.zip
   sudo mkdir -p /opt/easytier
   sudo cp easytier-linux-x86_64/easytier-core easytier-linux-x86_64/easytier-cli /opt/easytier/
   sudo chmod +x /opt/easytier/easytier-core /opt/easytier/easytier-cli
   ```

2. 在前台试运行。输出中出现监听地址即表示启动成功，按 `Ctrl+C` 结束。

   ```bash
   /opt/easytier/easytier-core --private-mode false --relay-network-whitelist "scaffolding-mc-*" \
     -l tcp://0.0.0.0:11010 -l udp://0.0.0.0:11010
   ```

3. 设为开机自动运行：

   ```bash
   sudo tee /etc/systemd/system/easytier-node.service > /dev/null <<'EOF'
   [Unit]
   Description=EasyTier node
   After=network-online.target
   Wants=network-online.target

   [Service]
   ExecStart=/opt/easytier/easytier-core --private-mode false --relay-network-whitelist "scaffolding-mc-*" -l tcp://0.0.0.0:11010 -l udp://0.0.0.0:11010
   Restart=always
   RestartSec=5

   [Install]
   WantedBy=multi-user.target
   EOF
   sudo systemctl daemon-reload
   sudo systemctl enable --now easytier-node
   ```

   运行 `systemctl status easytier-node` 可查看运行状态。

4. 放行端口。云服务器须在控制台的安全组或防火墙中放行 TCP 与 UDP 的 11010；服务器自身开启了防火墙时，还需执行对应的命令：

   ```bash
   # ufw
   sudo ufw allow 11010/tcp && sudo ufw allow 11010/udp
   # firewalld
   sudo firewall-cmd --permanent --add-port=11010/tcp --add-port=11010/udp && sudo firewall-cmd --reload
   ```

### 参数说明

| 参数 | 作用 |
| --- | --- |
| `--private-mode false` | 允许各个联机房间接入本节点 |
| `--relay-network-whitelist "scaffolding-mc-*"` | 只为 Campfire 的联机房间转发数据，其他网络无法借用本节点中转 |
| `-l tcp://0.0.0.0:11010 -l udp://0.0.0.0:11010` | 在 TCP 与 UDP 的 11010 端口接受连接，并同时监听 IPv6 |
| `--foreign-relay-bps-limit 2097152` | 可选，限制中转速率，单位为字节每秒，此例为 2 MB/s |

节点不创建虚拟网卡，也不分配虚拟地址，仅接受连接并转发数据。

## 在 Windows 上运行

1. 解压 `easytier-windows-x86_64-v2.6.4.zip`，在 `easytier-core.exe` 所在的文件夹中打开 PowerShell，运行：

   ```powershell
   .\easytier-core.exe --private-mode false --relay-network-whitelist "scaffolding-mc-*" -l tcp://0.0.0.0:11010 -l udp://0.0.0.0:11010
   ```

2. Windows 询问是否允许其访问网络时，请选择允许。
3. 使用家用宽带时，在路由器中将 TCP 与 UDP 的 11010 转发到这台电脑。

关闭窗口后节点即停止运行。需要长期运行时，推荐使用 Linux 服务器。

## 检验与使用

1. 在 Campfire 的 **设置 › 联机 › 中转服务器 › 自定义节点** 中填入节点地址，例如 `tcp://203.0.113.10:11010`；使用域名时写作 `tcp://node.example.com:11010`。
2. 好友填入同一地址后，双方即可经由此节点互相发现与中转。
3. 创建并加入房间后，在服务器上运行 `/opt/easytier/easytier-cli peer list-foreign`，列表中出现以 `scaffolding-mc-` 开头的网络，即表示房间已连接到节点。

自定义节点与内置节点同时使用，节点暂时不可用时，房间仍可经内置节点联机。自定义节点的写法见[网络与隐私](./network#自定义节点)。

## 分享给更多玩家

- 将地址告知好友，各自填入自定义节点即可共同使用。
- 节点长期稳定、愿意向所有玩家开放时，可以在 **联机设置 › 人人为我，我为人人** 中点击 **提交节点**，填写节点地址、名称、地区与线路，并留下 QQ 号或手机号。软件会先从本机测试节点能否连通，再提交审核。
- 开发者测试并审核通过后，节点将加入所有 Campfire 的中转服务器列表，以填写的名称显示为提供者。联系方式仅开发者可见，用于审核期间的沟通。
- 审核期间请保持节点在线。节点长期无法连接时，可能会被停用。

## 停止节点

- 前台运行时，按 `Ctrl+C` 或关闭窗口。
- 已设为开机自动运行时，执行 `sudo systemctl disable --now easytier-node`；彻底移除时，再删除 `/etc/systemd/system/easytier-node.service` 与 `/opt/easytier`。
