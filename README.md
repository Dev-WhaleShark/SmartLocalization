# SmartLocalization

Find UI Toolkit strings that still need a localization decision. This Unity 6 Editor tool scans UXML under `Assets/` and lists the file, line, property, and original text. Click a result to select its asset in the Project window.

## 설치하고 예제 확인하기

1. Unity 6 프로젝트의 **Window → Package Management → Package Manager**를 엽니다.
2. **+ → Install package from Git URL**을 선택합니다. 아래 주소에서 `COMMIT_SHA`를 이 README와 `package.json`이 들어 있는 커밋의 SHA로 바꿔 입력합니다. 저장소를 내려받았다면 **Install package from disk**에서 루트의 `package.json`을 선택해도 됩니다.

   ```text
   https://github.com/Dev-WhaleShark/SmartLocalization.git#COMMIT_SHA
   ```

3. 패키지의 **Samples** 탭에서 **UXML Audit Example**을 가져옵니다.
4. **Tools → Smart Localization → Audit UXML Text**를 열고 **Scan Assets**를 누릅니다. 결과를 클릭하면 Project 창에서 해당 파일을 선택합니다.

예제 `Menu.uxml`에서 아래 세 항목을 확인할 수 있습니다. 같은 파일의 `Captain` 문구에는 `text` 바인딩이 있어 결과에서 빠집니다. 프로젝트에 다른 UXML이 있으면 그 결과도 함께 표시됩니다.

| 줄 | 속성 | 원문 |
| --- | --- | --- |
| 3 | `Label.text` | 원정 준비 |
| 5 | `Button.text` | 출항 |
| 6 | `Button.tooltip` | 탐사를 시작합니다 |

## What the audit covers

- Nonblank `text`, `label`, and `tooltip` attributes on elements in the Unity runtime or Editor UI namespaces, or unqualified elements. Each match points to the attribute's own source line.
- For a property's direct `Bindings` block, a `DataBinding` that writes to that property or a Unity Localization `LocalizedString` suppresses its preview literal. A `ToSource` binding keeps the literal in the results.
- The scan reads source files. Text assigned from C#, custom control namespaces, uGUI/TMP prefabs, and generated UI need separate review. A finding is a candidate for human review, including text you intend to keep. Import or XML read errors appear next to the affected asset.

## Reproduce the scanner checks

With a .NET 8 SDK, run the following command from the repository root. It compiles the same scanner source used by the Editor window. The importable sample above also gives you a short in-Editor check.

```sh
dotnet run --project "Tests~/ScannerChecks"
```

If the audit misses a string or flags a bound property, a useful issue includes the Unity version, a minimal UXML snippet, and the expected result.
