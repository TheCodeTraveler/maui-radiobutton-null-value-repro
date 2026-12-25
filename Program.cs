using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Xaml;

ScenarioRunner.UseInlineDispatcher();

// 9.0.0 is the control for the regression: there the same code gives the right result
var isRegressedVersion = ScenarioRunner.MauiVersion.Major >= 10;

return ScenarioRunner.Run(args,
[
	new("bug", ShowsBug: isRegressedVersion,
	[
		new("XAML page: \"Yes\" is selected, the user taps \"I don't know\"", "\"I don't know\" checked True, view model null", () => PickDontKnow("{x:Null}"), "\"I don't know\" checked False, view model null"),
		new("C#: check \"yes\", then the button whose Value is null", "\"yes\" checked False, second button checked True", () => CheckInCode(null), "\"yes\" checked False, second button checked False"),
	]),
	new("control", ShowsBug: false,
	[
		new("XAML page: the same button with Value=\"unknown\"", "\"I don't know\" checked True, view model unknown", () => PickDontKnow("unknown")),
		new("C#: the second button's Value is \"unknown\"", "\"yes\" checked False, second button checked True", () => CheckInCode("unknown")),
	]),
	new("workaround", ShowsBug: false,
	[
		new("The button's Value is \"unknown\" and the view model turns it into null", "\"I don't know\" checked True, view model null", PickDontKnowWithPlaceholder),
	]),
]);

static string PickDontKnow(string dontKnowValue)
{
	var survey = new Survey { Answer = "yes" };
	var dontKnow = LoadButtons(survey, nameof(Survey.Answer), dontKnowValue);
	Tap(dontKnow);
	return $"\"I don't know\" checked {dontKnow.IsChecked}, view model {survey.Answer ?? "null"}";
}

static string PickDontKnowWithPlaceholder()
{
	var survey = new Survey { Answer = "yes" };
	var dontKnow = LoadButtons(survey, nameof(Survey.AnswerChoice), Survey.unknownChoice);
	Tap(dontKnow);
	return $"\"I don't know\" checked {dontKnow.IsChecked}, view model {survey.Answer ?? "null"}";
}

static string CheckInCode(string? secondValue)
{
	var layout = new VerticalStackLayout();
	RadioButtonGroup.SetGroupName(layout, "answer");
	var yes = new RadioButton { Value = "yes" };
	var second = new RadioButton { Value = secondValue };
	layout.Add(yes);
	layout.Add(second);
	yes.IsChecked = true;
	second.IsChecked = true;
	return $"\"yes\" checked {yes.IsChecked}, second button checked {second.IsChecked}";
}

static RadioButton LoadButtons(Survey survey, string selectedValuePath, string dontKnowValue)
{
	var page = new ContentPage { BindingContext = survey };
	page.LoadFromXaml($$"""
		<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui" xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml">
			<VerticalStackLayout RadioButtonGroup.GroupName="answer" RadioButtonGroup.SelectedValue="{Binding {{selectedValuePath}}}">
				<RadioButton Content="Yes" Value="yes" />
				<RadioButton Content="No" Value="no" />
				<RadioButton Content="I don't know" Value="{{dontKnowValue}}" />
			</VerticalStackLayout>
		</ContentPage>
		""");
	return (RadioButton)((VerticalStackLayout)page.Content)[2];
}

// What the platform handlers do when the user taps a radio button
static void Tap(IRadioButton radioButton) => radioButton.IsChecked = true;

sealed class Survey : ViewModel
{
	public const string unknownChoice = "unknown";

	string? answer;

	public string? Answer { get => answer; set => Set(ref answer, value); }

	public string? AnswerChoice
	{
		get => Answer ?? unknownChoice;
		set => Answer = value is unknownChoice ? null : value;
	}
}
