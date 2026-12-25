# maui-radiobutton-null-value-repro

Regression in .NET MAUI: a `RadioButton` whose `Value` is `null` unchecks itself when it is selected after another button of its group. It works in 9.0.0 and fails in 10.0.130 and 11.0.20.

Issue: not filed yet

## Run it

```shell
dotnet run -c Release
```

It needs the .NET SDK 11.0.100 or a later 11.0 SDK (`global.json`), but no workload, device or emulator. It is a console app.

Run one scenario with `dotnet run -c Release -- bug`. The scenarios are `bug`, `control` and `workaround`. `bug` exits with 0 only when every result is wrong. 9.0.0 does not have the bug, so there `bug` expects every result to be right, which proves the regression. The other scenarios exit with 0 only when every result is right. With no argument, all of them run.

## Expected and actual

| Scenario | Case | Expected | Actual on 9.0.0 | Actual on 10.0.130 and 11.0.20 |
|---|---|---|---|---|
| `bug` | Bound SelectedValue: "Yes" is selected, the user taps "I don't know" | "I don't know" checked True, view model null | "I don't know" checked True, view model null | **"I don't know" checked False, view model null** |
| `bug` | C#: check "yes", then the button whose Value is null | "yes" checked False, second button checked True | "yes" checked False, second button checked True | **"yes" checked False, second button checked False** |
| `control` | Bound SelectedValue, the same button with Value="unknown" | "I don't know" checked True, view model unknown | "I don't know" checked True, view model unknown | "I don't know" checked True, view model unknown |
| `control` | C#: the second button's Value is "unknown" | "yes" checked False, second button checked True | "yes" checked False, second button checked True | "yes" checked False, second button checked True |
| `workaround` | The button's Value is "unknown" and the view model turns it into null | "I don't know" checked True, view model null | "I don't know" checked True, view model null | "I don't know" checked True, view model null |

- A typical case is an "I don't know" option with `Value="{x:Null}"`.
- `control` is the same code with `Value="unknown"`.
- `workaround`: give the button a value that isn't `null`, and let the view model turn it into `null`.
- The console app writes `IRadioButton.IsChecked`, as the platform handlers do on a tap.

## Versions

- `Microsoft.Maui.Controls` 11.0.20 (the default) on `net11.0`
- [CI](.github/workflows/repro.yml) runs each scenario on 9.0.0, 10.0.130 and 11.0.20
- .NET SDK 11.0.100
- Another version: `dotnet run -c Release -p:MauiVersion=10.0.130`

## Why it happens

At tag 11.0.20:

When `SelectedValue` becomes `null`, the group unchecks every checked button, also the one that was just checked and whose own `Value` is `null` ([`RadioButtonGroupController.cs` L165-L172](https://github.com/dotnet/maui/blob/85a476d96bf7ec229fc2101ac8eb7e57fa7cf806/src/Controls/src/Core/RadioButton/RadioButtonGroupController.cs#L165-L172)). We also ran the smallest form of this on other versions: 10.0.11 is the first that unchecks the button. 9.0.120 to 10.0.10 keep it checked but put the button itself into `SelectedValue`.

[dotnet/maui#31175](https://github.com/dotnet/maui/pull/31175) added that branch. [dotnet/maui#32604](https://github.com/dotnet/maui/pull/32604) allowed `null` values again after [dotnet/maui#32466](https://github.com/dotnet/maui/issues/32466).

## Suggested fix

Not built into .NET MAUI and not tested.

```diff
-if (radioButton.IsChecked)
+// A checked button whose own Value is null is the selection
+if (radioButton.IsChecked && radioButton.Value is not null)
```
