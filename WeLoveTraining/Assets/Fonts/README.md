# Fonts

Inter (v4.1, SIL Open Font License, see Inter-LICENSE.txt): Regular, Medium, SemiBold, Bold.

Files here are embedded with Build Action = Resource (the csproj includes `Assets\Fonts\*.ttf`).
The app font is chosen by `AppFontFamily` in `Styles/Tokens/Typography.xaml`.

To add a weight (for example italic), drop the static .ttf here and rebuild.
Use static files, not the variable font: WPF does not handle variable fonts well.
