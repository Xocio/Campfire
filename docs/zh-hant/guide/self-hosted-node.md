# 架設連線節點

人人為我，我為人人。Campfire 的內建節點均由社群成員無償提供。擁有公網 IP 的伺服器或電腦，可以自行架設一個連線節點，供自己與好友使用；節點長期穩定時，也可以分享給更多玩家。

節點完全由你自行執行與管理，Campfire 不會將任何電腦自動變為節點。

## 節點的作用

連線節點幫助同一房間的玩家互相發現；玩家之間無法直連時，遊戲資料經節點中轉。遊戲資料在玩家之間加密傳輸，節點無法讀取其內容。

## 準備

| 項目 | 要求 |
| --- | --- |
| 裝置 | 長期開機的雲端伺服器、家用伺服器或電腦，建議使用雲端伺服器 |
| 網路 | 公網 IPv4 地址，或可從外網連線的 IPv6 地址。手機熱點、校園網路與公司網路通常不具備 |
| 埠 | 一個可從外網存取的埠，本頁以 TCP 與 UDP 的 11010 為例 |

使用家用寬頻時，電信業者須分配公網 IP，並在路由器中將該埠轉送到執行節點的裝置。

::: warning 執行前請了解
- 連線到節點的玩家可以得知節點的 IP 地址。以家用寬頻架設時，暴露的是家中的公網 IP。
- 公開的節點可能遭受掃描或流量攻擊。
- 中轉會持續佔用上傳頻寬與流量。部分電信業者會對長時間大量上傳的家用寬頻限速，甚至暫停服務；按流量計費的雲端伺服器請設定限速，並留意費用。
:::

## 下載

節點使用開源網路元件 EasyTier，建議選用與 Campfire 相同的 2.6.4 版本。發佈頁位於 [GitHub](https://github.com/EasyTier/EasyTier/releases/tag/v2.6.4) 與 [Gitee](https://gitee.com/easytier/EasyTier/releases)，請依系統選擇檔案：

| 系統 | 檔案 |
| --- | --- |
| Linux x86_64 | `easytier-linux-x86_64-v2.6.4.zip` |
| Linux ARM64 | `easytier-linux-aarch64-v2.6.4.zip` |
| Windows x64 | `easytier-windows-x86_64-v2.6.4.zip` |

## 在 Linux 上執行

以下指令以 x86_64 為例，ARM64 裝置請將檔名中的 `x86_64` 替換為 `aarch64`。

1. 下載並解壓縮。中國大陸的伺服器可將地址替換為 Gitee 的 `https://gitee.com/easytier/EasyTier/releases/download/v2.6.4/easytier-linux-x86_64-v2.6.4.zip`。

   ```bash
   curl -LO https://github.com/EasyTier/EasyTier/releases/download/v2.6.4/easytier-linux-x86_64-v2.6.4.zip
   unzip easytier-linux-x86_64-v2.6.4.zip
   sudo mkdir -p /opt/easytier
   sudo cp easytier-linux-x86_64/easytier-core easytier-linux-x86_64/easytier-cli /opt/easytier/
   sudo chmod +x /opt/easytier/easytier-core /opt/easytier/easytier-cli
   ```

2. 在前景試執行。輸出中出現監聽地址即表示啟動成功，按 `Ctrl+C` 結束。

   ```bash
   /opt/easytier/easytier-core --private-mode false --relay-network-whitelist "scaffolding-mc-*" \
     -l tcp://0.0.0.0:11010 -l udp://0.0.0.0:11010
   ```

3. 設為開機自動執行：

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

   執行 `systemctl status easytier-node` 可檢視執行狀態。

4. 放行埠。雲端伺服器須在主控台的安全群組或防火牆中放行 TCP 與 UDP 的 11010；伺服器本身開啟了防火牆時，還需執行對應的指令：

   ```bash
   # ufw
   sudo ufw allow 11010/tcp && sudo ufw allow 11010/udp
   # firewalld
   sudo firewall-cmd --permanent --add-port=11010/tcp --add-port=11010/udp && sudo firewall-cmd --reload
   ```

### 參數說明

| 參數 | 作用 |
| --- | --- |
| `--private-mode false` | 允許各個連線房間接入本節點 |
| `--relay-network-whitelist "scaffolding-mc-*"` | 只為 Campfire 的連線房間轉發資料，其他網路無法借用本節點中轉 |
| `-l tcp://0.0.0.0:11010 -l udp://0.0.0.0:11010` | 在 TCP 與 UDP 的 11010 埠接受連線，並同時監聽 IPv6 |
| `--foreign-relay-bps-limit 2097152` | 選用，限制中轉速率，單位為位元組每秒，此例為 2 MB/s |

節點不建立虛擬網路卡，也不分配虛擬地址，僅接受連線並轉發資料。

## 在 Windows 上執行

1. 解壓縮 `easytier-windows-x86_64-v2.6.4.zip`，在 `easytier-core.exe` 所在的資料夾中開啟 PowerShell，執行：

   ```powershell
   .\easytier-core.exe --private-mode false --relay-network-whitelist "scaffolding-mc-*" -l tcp://0.0.0.0:11010 -l udp://0.0.0.0:11010
   ```

2. Windows 詢問是否允許其存取網路時，請選擇允許。
3. 使用家用寬頻時，在路由器中將 TCP 與 UDP 的 11010 轉送到這台電腦。

關閉視窗後節點即停止執行。需要長期執行時，建議使用 Linux 伺服器。

## 檢驗與使用

1. 在 Campfire 的 **設定 › 連線 › 中轉伺服器 › 自定義節點** 中填入節點地址，例如 `tcp://203.0.113.10:11010`；使用網域名稱時寫作 `tcp://node.example.com:11010`。
2. 好友填入同一地址後，雙方即可經由此節點互相發現與中轉。
3. 建立並加入房間後，在伺服器上執行 `/opt/easytier/easytier-cli peer list-foreign`，列表中出現以 `scaffolding-mc-` 開頭的網路，即表示房間已連線到節點。

自定義節點與內建節點同時使用，節點暫時無法使用時，房間仍可經內建節點連線。自定義節點的寫法見[網路與隱私](./network#自定義節點)。

## 分享給更多玩家

- 將地址告知好友，各自填入自定義節點即可共同使用。
- 節點長期穩定、願意向所有玩家開放時，可以在 **連線設定 › 人人為我，我為人人** 中點選 **提交節點**，填寫節點地址、名稱、地區與線路，並留下 QQ 號或手機號碼。軟體會先從本機測試節點能否連通，再提交審核。
- 開發者測試並審核通過後，節點將加入所有 Campfire 的中轉伺服器列表，以填寫的名稱顯示為提供者。聯絡方式僅開發者可見，用於審核期間的溝通。
- 審核期間請保持節點在線。節點長期無法連線時，可能會被停用。

## 停止節點

- 前景執行時，按 `Ctrl+C` 或關閉視窗。
- 已設為開機自動執行時，執行 `sudo systemctl disable --now easytier-node`；徹底移除時，再刪除 `/etc/systemd/system/easytier-node.service` 與 `/opt/easytier`。
