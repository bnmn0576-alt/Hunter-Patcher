# Hunter Patcher 0.5.1

[Download Hunter-Patcher-0.5.1.zip](https://github.com/bnmn0576-alt/Hunter-Patcher/releases/download/v0.5.1/Hunter-Patcher-0.5.1.zip) · [Latest release](https://github.com/bnmn0576-alt/Hunter-Patcher/releases/latest)

Optional Windows x64 tool for merging Hunter 1.0.0 with Free Reign 1.1.2 and Nightreign Seamless Co-op. Regular Hunter expeditions do not require it.

## Installation

1. Close Nightreign. Start with a clean Hunter 1.0.0 folder. Install the separately downloaded Nightreign Seamless Co-op folder at `Hunter/SeamlessCoop`.
2. Extract the release ZIP inside Hunter-1.0.0. Hunter-Patcher.cmd, tools and Hunter should be side by side. Keep the entire tools folder. Do not mix it with older patchers.
3. Open Hunter-Patcher.cmd and keep the console open. Choose the extracted Free Reign 1.1.2 folder, verify the Nightreign Game folder and click Merge.
4. Wait for the verified output path. Review Hunter's save instructions and use ME3 to open Play/Hunter-FreeReign-Seamless.me3. Additional merges create dated folders. Keep Play private because it contains a copy of your co-op settings.

The portable package includes Microsoft .NET Desktop Runtime 10.0.16 x64. No separate .NET installation is required. The only EXE is Microsoft's signed dotnet.exe. The tool does not launch the game or transfer saves. Hunter, Free Reign, Seamless Co-op and game files are separate.

## طريقة التركيب

أغلق اللعبة وفك ضغط حزمة الإصدار بجانب مجلد Hunter في نسخة نظيفة. ضع مجلد SeamlessCoop داخل Hunter بشكل منفصل. افتح Hunter-Patcher.cmd واترك نافذة الأوامر مفتوحة. حدد مجلد فري رين ومجلد اللعبة واضغط Merge. بعد اكتمال الدمج افتح ملف ME3 داخل Play. لا تشارك مجلد Play لاحتوائه على نسخة من إعداداتك الخاصة. لا تحتاج إلى تثبيت دوت نت.

## Development

Use the release asset above for installation. GitHub's automatic source archives omit runtime libraries. See SOURCE.txt for dependencies and build instructions. Copy the source files and Build.ps1 to a source directory beside the extracted kit directory to rebuild. The patcher code is licensed under GPL-3.0. See LICENSE and the notices in the portable package.
