# 搭建聯機節點

人人為我，我為人人。Campfire 嘅內置節點均由社區成員無償提供。有公網 IP 嘅服務器或電腦，可以自行搭建一個聯機節點，畀自己同朋友使用；節點長期穩定嘅話，亦可以分享畀更多玩家。

節點完全由你自行運行與管理，Campfire 唔會將任何電腦自動變成節點。

## 節點嘅作用

聯機節點幫助同一房間嘅玩家互相發現；玩家之間冇辦法直連時，遊戲數據經節點中轉。遊戲數據喺玩家之間加密傳輸，節點冇辦法讀取其內容。

## 準備

| 項目 | 要求 |
| --- | --- |
| 設備 | 長期開機嘅雲服務器、家用服務器或電腦，推薦使用雲服務器 |
| 網絡 | 公網 IPv4 地址，或者可以從外網連接嘅 IPv6 地址。手機熱點、校園網同公司網絡通常唔具備 |
| 端口 | 一個可以從外網訪問嘅端口，本頁以 TCP 與 UDP 嘅 11010 為例 |

使用家用寬帶時，運營商須分配公網 IP，並喺路由器將該端口轉發到運行節點嘅設備。

::: warning 運行前請了解
- 連接到節點嘅玩家可以得知節點嘅 IP 地址。以家用寬帶搭建時，暴露嘅係屋企嘅公網 IP。
- 公開嘅節點可能遭受掃描或流量攻擊。
- 中轉會持續佔用上傳帶寬與流量。部分運營商會對長時間大量上傳嘅家用寬帶限速，甚至暫停服務；按流量計費嘅雲服務器請設置限速，並留意費用。
:::

## 下載

節點使用開源網絡組件 EasyTier，建議選用與 Campfire 相同嘅 2.6.4 版本。發佈頁位於 [GitHub](https://github.com/EasyTier/EasyTier/releases/tag/v2.6.4) 與 [Gitee](https://gitee.com/easytier/EasyTier/releases)，請按系統揀選文件：

| 系統 | 文件 |
| --- | --- |
| Linux x86_64 | `easytier-linux-x86_64-v2.6.4.zip` |
| Linux ARM64 | `easytier-linux-aarch64-v2.6.4.zip` |
| Windows x64 | `easytier-windows-x86_64-v2.6.4.zip` |

## 喺 Linux 上運行

以下命令以 x86_64 為例，ARM64 設備請將文件名中嘅 `x86_64` 換成 `aarch64`。

1. 下載並解壓。中國大陸嘅服務器可以將地址換成 Gitee 嘅 `https://gitee.com/easytier/EasyTier/releases/download/v2.6.4/easytier-linux-x86_64-v2.6.4.zip`。

   ```bash
   curl -LO https://github.com/EasyTier/EasyTier/releases/download/v2.6.4/easytier-linux-x86_64-v2.6.4.zip
   unzip easytier-linux-x86_64-v2.6.4.zip
   sudo mkdir -p /opt/easytier
   sudo cp easytier-linux-x86_64/easytier-core easytier-linux-x86_64/easytier-cli /opt/easytier/
   sudo chmod +x /opt/easytier/easytier-core /opt/easytier/easytier-cli
   ```

2. 喺前台試運行。輸出中出現監聽地址即表示啟動成功，按 `Ctrl+C` 結束。

   ```bash
   /opt/easytier/easytier-core --private-mode false --relay-network-whitelist "scaffolding-mc-*" \
     -l tcp://0.0.0.0:11010 -l udp://0.0.0.0:11010
   ```

3. 設為開機自動運行：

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

   運行 `systemctl status easytier-node` 可以查看運行狀態。

4. 放行端口。雲服務器須喺控制台嘅安全組或防火牆放行 TCP 與 UDP 嘅 11010；服務器本身開咗防火牆時，仲需要執行對應嘅命令：

   ```bash
   # ufw
   sudo ufw allow 11010/tcp && sudo ufw allow 11010/udp
   # firewalld
   sudo firewall-cmd --permanent --add-port=11010/tcp --add-port=11010/udp && sudo firewall-cmd --reload
   ```

### 參數說明

| 參數 | 作用 |
| --- | --- |
| `--private-mode false` | 容許各個聯機房間接入本節點 |
| `--relay-network-whitelist "scaffolding-mc-*"` | 只為 Campfire 嘅聯機房間轉發數據，其他網絡冇辦法借用本節點中轉 |
| `-l tcp://0.0.0.0:11010 -l udp://0.0.0.0:11010` | 喺 TCP 與 UDP 嘅 11010 端口接受連接，並同時監聽 IPv6 |
| `--foreign-relay-bps-limit 2097152` | 可選，限制中轉速率，單位為字節每秒，此例為 2 MB/s |

節點唔創建虛擬網卡，亦唔分配虛擬地址，只接受連接並轉發數據。

## 喺 Windows 上運行

1. 解壓 `easytier-windows-x86_64-v2.6.4.zip`，喺 `easytier-core.exe` 所在嘅文件夾打開 PowerShell，運行：

   ```powershell
   .\easytier-core.exe --private-mode false --relay-network-whitelist "scaffolding-mc-*" -l tcp://0.0.0.0:11010 -l udp://0.0.0.0:11010
   ```

2. Windows 詢問是否容許佢訪問網絡時，請揀容許。
3. 使用家用寬帶時，喺路由器將 TCP 與 UDP 嘅 11010 轉發到呢部電腦。

關閉窗口後節點即停止運行。需要長期運行時，推薦使用 Linux 服務器。

## 檢驗與使用

1. 喺 Campfire 嘅 **設置 › 聯機 › 中轉服務器 › 自定義節點** 填入節點地址，例如 `tcp://203.0.113.10:11010`；使用域名時寫成 `tcp://node.example.com:11010`。
2. 朋友填入同一地址後，雙方即可經由此節點互相發現與中轉。
3. 創建並加入房間後，喺服務器上運行 `/opt/easytier/easytier-cli peer list-foreign`，列表中出現以 `scaffolding-mc-` 開頭嘅網絡，即表示房間已連接到節點。

自定義節點與內置節點同時使用，節點暫時用唔到時，房間仍可經內置節點聯機。自定義節點嘅寫法見[網絡與隱私](./network#自定義節點)。

## 分享畀更多玩家

- 將地址話畀朋友知，各自填入自定義節點即可共同使用。
- 節點長期穩定、願意向所有玩家開放時，可以喺 **聯機設置 › 人人為我，我為人人** 撳 **提交節點**，填寫節點地址、名稱、地區同線路，並留低 QQ 號或者手機號碼。軟件會先喺本機測試節點連唔連得通，再提交審核。
- 開發者測試並審核通過之後，節點會加入所有 Campfire 嘅中轉服務器列表，以填寫嘅名稱顯示為提供者。聯絡方式只有開發者睇到，用於審核期間嘅溝通。
- 審核期間請保持節點在線。節點長期連唔到嘅話，可能會被停用。

## 停止節點

- 前台運行時，按 `Ctrl+C` 或關閉窗口。
- 已設為開機自動運行時，執行 `sudo systemctl disable --now easytier-node`；徹底移除時，再刪除 `/etc/systemd/system/easytier-node.service` 與 `/opt/easytier`。
