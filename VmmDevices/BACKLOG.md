# BACKLOG (今後の課題)

## エフェクト
- [ ] **VMM のキーボードエフェクトを再現する。** VMM の `ParticleStore` で `MangaTypingEffectIndex` を選ぶと、打鍵のたびにマンガ風の Text が出る。
      - 参照: `VMagicMirror/Assets/Baku/VMagicMirror/Scripts/Environment/Particle/ParticleStore.cs`
      - 必要なもの: TextMeshPro またはテキストのパーティクル。Playground ではプレハブもパーティクルモジュールも使えないため、Mod化(Unity 2021.3.45f2 + Warudo SDK)の段階で行う。
      - 案: 打鍵した文字(ランダム化中は置き換え後の文字)を、キーの上からポップさせてフェードする。
- [ ] パーティクル(波紋・粒): キーを押したとき、マウスを動かしている間、クリックした瞬間(VMM の `RequestMouseMoveParticle` / `RequestMouseClickParticle`)。
- [ ] 発光をもっと豊かにする: Emission と Bloom を使う。Playground の Unlit シェーダーでは色を変えるだけなので、Mod化の段階で行う。

## 見た目
- [ ] VMM のキーキャップ/パッドのテクスチャ(`Resources/Textures/Key.png`, `Pad.png`)を使う。Mod化の段階で行う。
- [x] ちゃんとしたゲームパッドのモデル: VMM の Negyek 製モデル (CC BY 4.0) をパーツ分割して導入済み。プロップを付いてこさせるモードも追加した。
- [ ] DualSense / DS4 形のモデル (今の VMM モデルは Xbox 型の配置)。Mod 化の段階か、CC のモデルを探して同じ手順で変換する。
- [ ] キーにラベルを表示する(`TextMesh` なら Playground でも使える可能性がある)。

## モーション
- [ ] 指を1本ずつ動かして打鍵・ボタン押下を表現する(VMM の `FingerController` / `GamepadFingerController` を移植)。
- [ ] ゲームパッドの揺れ(VMM の `InputBasedJitter` / `TimeBasedJitter`)。
- [ ] スティックに合わせて体を傾ける(VMM の `GamepadBasedBodyLean`)。
- [ ] 肘の向きを自然にする(BendGoal の自動設定、VMM の `ElbowMotionModifier`)。
- [ ] VRM 正規化されていないキャラクターでも手首の回転が合うようにする(今は VRM0 正規化の T ポーズを基準に計算している)。

## 入力
- [ ] FS ブリッジ用のブループリントを自動で生成する。FS ノードの型IDがわかれば `Graph.AddNode(typeId)` で作れる。
- [ ] Unity Input System がフォーカスなしでも動くなら、FS を使わない構成も選べるようにする(Phase 0 の結果しだい)。

## Mod化 (Phase 4)
- [ ] Unity 2021.3.45f2 をインストールする(今入っているのは 2021.1.22f1 と 2022.3.x)。
- [ ] Warudo SDK でプラグインMod のプロジェクトを作り、`VmmDevices/*.cs` をそのまま移す。
- [ ] 半透明用のシェーダー、パーティクル、モデル、テクスチャを同梱する。
