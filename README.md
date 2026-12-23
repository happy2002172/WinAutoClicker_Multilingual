# WinAutoClicker--Windows滑鼠&鍵盤連點器 多國語言版 V1.4

## 新增：F6 定時循環執行
- 每次循環時間：30 秒、1 分鐘、5 分鐘、10 分鐘、自訂秒數。
- 循環次數：可自行設定，預設 10 次。
- 按 F6 開始後，程式會依照「每次循環時間 × 循環次數」持續執行目前選定的滑鼠連點或鍵盤連按。
- 完成設定循環後自動停止。
- 執行中按 F7 可隨時手動停止。
- 畫面顯示目前循環及剩餘時間。
- 保留原本毫秒間隔數字輸入及拖動滑桿、執行次數上限、四國語言:繁體中文、英文、日文、韓文。

## 範例
每次循環 1 分鐘、循環 10 次：按 F6 後最多執行 10 分鐘，完成後自動停止；中途按 F7 可立即停止。

## 編譯
需要 Windows x64 與 .NET 8 SDK。雙擊 Build.bat 即可產生較小的單檔 EXE。

本版本採用 framework-dependent 發佈，目標電腦必須先安裝 **.NET 8 Desktop Runtime (x64)**。這樣 EXE 不必內含整套 .NET 執行環境，檔案會明顯縮小。若目標電腦沒有安裝 Runtime，程式將無法啟動。

手動編譯指令：
`dotnet publish -c Release -r win-x64 --self-contained false /p:PublishSingleFile=true /p:DebugType=None /p:DebugSymbols=false`

EXE：`bin\Release\net8.0-windows\win-x64\publish\WinAutoClicker.exe`
