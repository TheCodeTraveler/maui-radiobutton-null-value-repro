# maui-radiobutton-null-value-repro

Regression in .NET MAUI: a `RadioButton` whose `Value` is `null` unchecks itself when it is selected after another button of its group. It works up to 9.0.111 and fails in 10.0.11 and later.

Issue: https://github.com/dotnet/maui/issues/42443

## Run it

```shell
dotnet run -c Release
```

It is a console app. It needs the .NET SDK 11.0.100 or a later 11.0 SDK (`global.json`), but no workload, device or emulator.

Run one scenario with `dotnet run -c Release -- bug`. The scenarios are `bug`, `control` and `workaround`. `bug` exits with 0 only when every result is exactly the wrong one in the table. 9.0.0 doesn't have the bug, so there `bug` exits with 0 only when every result is right. The other scenarios exit with 0 only when every result is right. With no argument, all of them run.

## Expected and actual

| Scenario | Case | Expected | Actual on 9.0.0 | Actual on 10.0.130 and 11.0.20 |
|---|---|---|---|---|
| `bug` | XAML page: "Yes" is selected, the user taps "I don't know" | "I don't know" checked True, view model null | "I don't know" checked True, view model null | **"I don't know" checked False, view model null** |
| `bug` | C#: check "yes", then a button without a Value | "yes" checked False, second button checked True | "yes" checked False, second button checked True | **"yes" checked False, second button checked False** |
| `control` | XAML page: the same button with Value="unknown" | "I don't know" checked True, view model unknown | "I don't know" checked True, view model unknown | "I don't know" checked True, view model unknown |
| `control` | C#: the second button's Value is "unknown" | "yes" checked False, second button checked True | "yes" checked False, second button checked True | "yes" checked False, second button checked True |
| `workaround` | The button's Value is "unknown" and the view model turns it into null | "I don't know" checked True, view model null | "I don't know" checked True, view model null | "I don't know" checked True, view model null |

- A typical case is an "I don't know" option with `Value="{x:Null}"`, or a button without a `Value` in a group whose other buttons have one.
- `control` is the same code with `Value="unknown"`.
- `workaround`: give the button a value that isn't `null`, and let the view model turn it into `null`.
- The tap: the app sets `IRadioButton.IsChecked`, as the Android and Windows handlers do.
- The page is loaded with `LoadFromXaml`, which stands in for `InitializeComponent()`. We also ran it as compiled XAML (`XamlC` and `SourceGen`) on 11.0.20, with the same result.

## Versions

- `Microsoft.Maui.Controls` 11.0.20 (the default) on `net11.0`
- [CI](.github/workflows/repro.yml) runs each scenario on 9.0.0, 10.0.130 and 11.0.20
- .NET SDK 11.0.100
- Another version: `dotnet run -c Release -p:MauiVersion=10.0.130`

## Why it happens

At tag 11.0.20:

When `SelectedValue` becomes `null`, the group unchecks every checked button, also the one that was just checked and whose own `Value` is `null` ([`RadioButtonGroupController.cs` L165-L172](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/RadioButton/RadioButtonGroupController.cs#L165-L172)). [dotnet/maui#31175](https://github.com/dotnet/maui/pull/31175) made a `null` selection uncheck the buttons, and [dotnet/maui#31772](https://github.com/dotnet/maui/pull/31772) added this branch for .NET 10.

We ran more versions. 9.0.111 is the last that is right, and 10.0.11 is the first that unchecks the button. 9.0.120 to 10.0.10 keep it checked but put the button itself into `SelectedValue`, which was [dotnet/maui#32466](https://github.com/dotnet/maui/issues/32466).

## Suggested fix

Leave a checked button alone when its own `Value` is `null`:

```diff
+++ b/src/Controls/src/Core/RadioButton/RadioButtonGroupController.cs
@@ -165,7 +165,8 @@
 					else
 					{
 						// Setting null - uncheck the selected radio button in the group
-						if (radioButton.IsChecked)
+						// A checked button whose own Value is null is the selection
+						if (radioButton.IsChecked && radioButton.Value is not null)
 						{
 							radioButton.SetValue(RadioButton.IsCheckedProperty, false, specificity: SetterSpecificity.FromHandler);
 						}
```

Tested by building .NET MAUI with [`proposed-fix.patch`](proposed-fix.patch), which also adds a unit test:

- With the change, every wrong result above becomes the expected one.
- The new unit test fails without the change. With it, all of `Controls.Core.UnitTests` passes: 6,837 tests on 11.0.20 and 10,005 on `main` (c508a27).
- It was not run on a device.
