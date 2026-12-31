# Armour Slot for Animals

v0.0.4 · Kenshi / Meitou Client 0.57.0 · API 11 · Windows x64

Allows player and NPC animals to wear armour. Install a compatible animal armour mod separately. Existing KEP armour mods that only require the animal armour slot generally work unchanged.

プレイヤーとNPCの動物に防具を装備できるようにします。防具は別途導入してください。KEPの動物用防具枠のみを必要とする既存MODは基本的にそのまま使えます。

[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3866470485)

## Build / ビルド

Install the .NET 11 SDK. Set `$client` to the directory containing the five assemblies listed below. Alternatively, put the five files in a local `lib` directory at the repository root and omit the `-p:MeitouDir` argument.

.NET 11 SDKを使用します。下記5ファイルがあるフォルダを `$client` に指定し、リポジトリ直下で実行します。ルートに `lib` を作成して5ファイルを置いた場合は `-p:MeitouDir` を省略できます。

- 0Harmony.dll
- MeitouClient.dll
- Meitou.Core.dll
- Meitou.Data.dll
- Meitou.Simulation.dll

```powershell
$client = 'D:\Games\MeitouClient'
dotnet build ./src/Lolu_AnimalArmour.csproj -c Release "-p:MeitouDir=$client"
```

## Installation / 導入

Copy the entire `artifacts/Armour Slot for Animals (Meitou Client Plugin)` folder into the Kenshi `mods` directory used by Meitou Client and enable `Armour Slot for Animals (Meitou Client Plugin).mod`. Avoid enabling a second copy from Workshop.

ビルド後に `artifacts/Armour Slot for Animals (Meitou Client Plugin)` をフォルダごとMeitou Clientで使用するKenshiの `mods` にコピーし、`Armour Slot for Animals (Meitou Client Plugin).mod` を有効にしてください。Workshop版との二重導入は避けてください。

The repository contains source and mod assets. Build the plugin DLL locally. RE_Kenshi is not required.

このリポジトリにはソースとMOD用ファイルを収録しています。DLLはビルドして生成します。RE_Kenshiは不要です。
