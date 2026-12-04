# Hosting a Node

Everyone helps everyone. Campfire's built-in nodes are all provided free of charge by community members. A server or computer with a public IP address can host a multiplayer node of its own, for you and your friends; a node that stays reliable can also be shared with other players.

You run and manage the node entirely yourself. Campfire never turns any computer into a node on its own.

## What a node does

Multiplayer nodes help players in the same room find each other; when players cannot connect directly, game traffic is relayed through a node. Game traffic is encrypted between players, and the node cannot read it.

## Requirements

| Item | Requirement |
| --- | --- |
| Device | A cloud server, home server or computer that stays on; a cloud server is recommended |
| Network | A public IPv4 address, or an IPv6 address reachable from the internet. Phone hotspots, campus and office networks usually have neither |
| Port | One port reachable from the internet; this page uses TCP and UDP 11010 |

On a home connection, your carrier must assign a public IP address, and the port must be forwarded on your router to the device running the node.

::: warning Before you start
- Players who connect to the node can learn its IP address. On a home connection, that is the public IP address of your home.
- A public node may be scanned or targeted by traffic attacks.
- Relaying uses upload bandwidth and traffic continuously. Some carriers throttle or even suspend home connections that upload heavily for long periods; on a cloud server billed by traffic, set a rate limit and keep an eye on costs.
:::

## Download

The node runs the open-source networking component EasyTier; version 2.6.4, the same one Campfire uses, is recommended. Releases are published on [GitHub](https://github.com/EasyTier/EasyTier/releases/tag/v2.6.4) and [Gitee](https://gitee.com/easytier/EasyTier/releases). Choose the file for your system:

| System | File |
| --- | --- |
| Linux x86_64 | `easytier-linux-x86_64-v2.6.4.zip` |
| Linux ARM64 | `easytier-linux-aarch64-v2.6.4.zip` |
| Windows x64 | `easytier-windows-x86_64-v2.6.4.zip` |

## Running on Linux

The commands below use x86_64; on ARM64, replace `x86_64` in the file names with `aarch64`.

1. Download and extract. Servers in mainland China can use the Gitee address `https://gitee.com/easytier/EasyTier/releases/download/v2.6.4/easytier-linux-x86_64-v2.6.4.zip` instead.

   ```bash
   curl -LO https://github.com/EasyTier/EasyTier/releases/download/v2.6.4/easytier-linux-x86_64-v2.6.4.zip
   unzip easytier-linux-x86_64-v2.6.4.zip
   sudo mkdir -p /opt/easytier
   sudo cp easytier-linux-x86_64/easytier-core easytier-linux-x86_64/easytier-cli /opt/easytier/
   sudo chmod +x /opt/easytier/easytier-core /opt/easytier/easytier-cli
   ```

2. Try it in the foreground. The node has started once its listener addresses appear in the output; press `Ctrl+C` to stop.

   ```bash
   /opt/easytier/easytier-core --private-mode false --relay-network-whitelist "scaffolding-mc-*" \
     -l tcp://0.0.0.0:11010 -l udp://0.0.0.0:11010
   ```

3. Start it automatically at boot:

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

   Run `systemctl status easytier-node` to check its state.

4. Open the port. On a cloud server, allow TCP and UDP 11010 in the security group or firewall of the provider's console; if the server runs its own firewall, also run the matching command:

   ```bash
   # ufw
   sudo ufw allow 11010/tcp && sudo ufw allow 11010/udp
   # firewalld
   sudo firewall-cmd --permanent --add-port=11010/tcp --add-port=11010/udp && sudo firewall-cmd --reload
   ```

### Options

| Option | Effect |
| --- | --- |
| `--private-mode false` | Lets multiplayer rooms connect to the node |
| `--relay-network-whitelist "scaffolding-mc-*"` | Relays traffic for Campfire rooms only; other networks cannot use the node as a relay |
| `-l tcp://0.0.0.0:11010 -l udp://0.0.0.0:11010` | Accepts connections on TCP and UDP port 11010, on IPv6 as well |
| `--foreign-relay-bps-limit 2097152` | Optional. Limits the relay rate in bytes per second; 2 MB/s in this example |

The node creates no virtual network adapter and takes no virtual address; it only accepts connections and relays traffic.

## Running on Windows

1. Extract `easytier-windows-x86_64-v2.6.4.zip`, open PowerShell in the folder containing `easytier-core.exe` and run:

   ```powershell
   .\easytier-core.exe --private-mode false --relay-network-whitelist "scaffolding-mc-*" -l tcp://0.0.0.0:11010 -l udp://0.0.0.0:11010
   ```

2. When Windows asks whether to allow it network access, allow it.
3. On a home connection, forward TCP and UDP 11010 on your router to this computer.

The node stops when the window is closed. For a node that runs around the clock, a Linux server is recommended.

## Checking and using the node

1. In Campfire, enter the node's address under **Settings › Multiplayer › Relay servers › Custom nodes**, such as `tcp://203.0.113.10:11010`, or `tcp://node.example.com:11010` with a domain name.
2. Once your friends enter the same address, you can find each other and relay through this node.
3. After a room is created and joined, run `/opt/easytier/easytier-cli peer list-foreign` on the server. A network whose name starts with `scaffolding-mc-` in the list shows that the room is connected to the node.

Custom nodes are used alongside the built-in ones, so rooms can still connect through built-in nodes while yours is unavailable. For the address format of custom nodes, see [Network and Privacy](./network#custom-nodes).

## Sharing with more players

- Give the address to your friends; each enters it under custom nodes to use it together.
- If the node stays reliable and you are willing to open it to all players, open **Multiplayer settings › Everyone Helps Everyone**, select **Submit a node**, and fill in the address, a name, the region and network, and a QQ number or phone number. Campfire first tests from your computer whether the node can be reached, then sends it for review.
- Once the developer has tested and approved it, the node joins the relay server list of every Campfire, with the name you entered shown as its provider. The contact is visible only to the developer and is used during the review.
- Keep the node online during the review. A node that stays unreachable may be disabled.

## Stopping the node

- In the foreground, press `Ctrl+C` or close the window.
- If it starts at boot, run `sudo systemctl disable --now easytier-node`; to remove it completely, also delete `/etc/systemd/system/easytier-node.service` and `/opt/easytier`.
