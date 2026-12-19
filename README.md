# warudo_my_input_devices (個人用)

Warudo に VMagicMirror 風のデバイスを足す、自分用の Playground スクリプト一式です。

- 半透明のキーボード (Glove80 対応)
- タッチパッド
- ゲームパッド
- 手の IK 制御

一般公開用ではありません。新しい PC で **自分が同じ環境を再現する**ためのメモです。

- 中身の詳細と調整方法: [VmmDevices/README.md](VmmDevices/README.md)
- 今後の課題: [VmmDevices/BACKLOG.md](VmmDevices/BACKLOG.md)
- ライセンス表記: [VmmDevices/NOTICE.md](VmmDevices/NOTICE.md)

---

## いちばん楽な方法: Claude Code に頼む

1. このリポジトリを clone します。
2. clone したフォルダで Claude Code を起動します。
3. 次の文をそのまま渡します。

```
CLAUDE.md と README.md を読んで、この PC の Warudo に VmmDevices をセットアップして。
終わったら、Warudo 上で私がやる操作を順番に教えて。
```

Claude はリポジトリ直下の [CLAUDE.md](CLAUDE.md) を自動で読みます。そこに書いてある内容は次のとおりです。

- 配置の手順
- 動作確認のしかた (Warudo のログの見方)
- Playground の制約
- 私の環境 (DS4 + DS4Windows、Glove80、MediaPipe)

Warudo の画面上の操作 (下の「Warudo 側の設定」) は自分でやる必要があります。手順は Claude が案内します。

---

## 自分で再現する方法

### 必要なもの

| もの | 必須か | 用途 |
|---|---|---|
| Warudo (Steam版) | 必須 | 本体 |
| PowerShell 7 (`pwsh`) | 必須 | `deploy.ps1` の実行 |
| .NET SDK 8 以上 | 推奨 | 配置前の型チェック。無い場合は `-SkipBuild` を付ける |
| Git | 推奨 | clone と更新 |
| Blender 4.1 以上 | 任意 | ゲームパッドのモデルデータを作り直すときだけ |
| DS4Windows + HidHide | 私の環境 | DS4 を Xbox パッドに見せる。FS Input Emitter は不要 |

### 1. スクリプトを Warudo に配置する

```powershell
git clone https://github.com/es2z/warudo_my_input_devices.git
cd warudo_my_input_devices\VmmDevices
pwsh ./deploy.ps1                                   # 型チェック → Playground へコピー
# Warudo の場所が違うとき:
pwsh ./deploy.ps1 -WarudoDir "D:\SteamLibrary\steamapps\common\Warudo"
# .NET SDK が無いとき:
pwsh ./deploy.ps1 -SkipBuild
# 取り外すとき:
pwsh ./deploy.ps1 -Remove
```

- 配置先は `Warudo_Data\StreamingAssets\Playground\VmmDevices\` です。Playground の直下には `VmmDevices_Loader.cs` も置きます。
  - Warudo は Playground 直下にファイルが無いと読み込みを飛ばすので、このファイルが必要です。
- Warudo が起動中なら自動で読み込まれます。
- 読み込めたかは、トーストか次のログで確認できます。
  - ログ: `%USERPROFILE%\AppData\LocalLow\HakuyaLabs\Warudo\Player.log`
  - 成功時のログ行: `Compiled assembly …`、`Found asset type Vmm…`

### 2. Warudo 側の設定

1. 今のシーンを複製して、作業用のシーンにします。
2. キャラクターの **アイドルアニメーション** を、棒立ち系にします。例: `AGIA_Idle_generic_01`。
   - パッドを持ったポーズのものは避けてください。
3. 以前の FlameStream (🔥) の Receiver やプロップは、オフにするか削除します。
4. 「アセットを追加」→ **VMM デバイス制御 (Hub)** を追加して、**「セットアップ (自動設定)」** を押します。
5. Hub の **「デバイスを VMagicMirror の基準位置に並べ直す」** を押します。
6. 「ポーズトラッキング - MediaPipe」ブループリントは **変更不要** です (手が映るとトラッキングが優先されます)。
7. 自分の好みに合わせます。
   - **VMM キーボード**: 「配列」= **Glove80**。左右の間隔・角度・テント角は実物に合わせます。
   - **VMM タッチパッド**: 「指の動かし方」= 相対。「手を戻したらパッドの中央から始める」= ON。
   - **VMM ゲームパッド**: 「入力元」= Unity Input System (DS4Windows の仮想 Xbox パッド)。「見た目」= VMM モデル。色はパーツごとに設定します。
   - **Hub の「肘」**: 肩が上がるときは「肘を寄せる強さ」を上げます。
8. シーンを保存します。

ゲームパッドが読めないときは、「VMM 動作確認 (Probe)」アセットを追加すると状況がわかります。
表示されるのは、シェーダー、キー・マウス入力、パッド、手の検出です。

---

## 更新するとき

```powershell
git pull
pwsh VmmDevices/deploy.ps1     # 変わったファイルだけコピーされ、Warudo が自動で再読み込みする
```

## フォルダ構成

```
VmmDevices/
  Hub/        手の状態遷移・IK・肘 (VmmDeviceHubAsset) と手のIKターゲット
  Keyboard/   キーボード (配列定義 KeyboardLayout.cs に Glove80 を含む)
  Touchpad/   タッチパッド
  Gamepad/    ゲームパッド (+ VMM モデルのメッシュデータ。自動生成)
  Common/     共通 (シェーダー・発光・デバイスの基底クラス)
  Nodes/      FS Input Receiver などとつなぐブループリントノード
  Probe/      動作確認用アセット
  tools/      export_vmm_gamepad.py (Blender でゲームパッドモデルを C# に変換)
  deploy.ps1  配置スクリプト
  VmmDevices.csproj  型チェック用 (Warudo には配置しない)
```
