Option Strict On
Option Explicit On

Friend NotInheritable Class SimpleUi
    'Logical pixel dimensions; WinForms scales these with the containing form's DPI.
    Friend Const NavigationRowHeight As Integer = 82
    Private Const NavigationWidth As Integer = 320
    Private Const NavigationHeight As Integer = 66
    Friend Shared ReadOnly Sky As Color = SkyAssets.Panel
    Friend Shared ReadOnly Blue As Color = SkyAssets.Bright
    Friend Shared ReadOnly Navy As Color = SkyAssets.Ink
    Friend Shared ReadOnly Body As Font = SkyAssets.UiFont(10.0F)
    Friend Shared ReadOnly Heading As Font = SkyAssets.UiFont(25.0F)
    Friend Shared ReadOnly ActionFont As Font = SkyAssets.UiFont(13.0F)
    Friend Shared ReadOnly NumberFont As Font = SkyAssets.UiFont(20.0F)

    'Keeps this shared helper from being instantiated.
    Private Sub New()
    End Sub

    'Creates a consistently sized and styled action button with the supplied caption.
    Friend Shared Function Action(caption As String) As Button
        Return New Button With {.Text = caption, .Font = ActionFont, .BackColor = Blue,
            .ForeColor = Color.White, .FlatStyle = FlatStyle.Flat, .Dock = DockStyle.Fill,
            .Margin = New Padding(8), .Cursor = Cursors.Hand, .UseVisualStyleBackColor = False}
    End Function

    'The same navigation dimensions are used by all five editor tabs.
    'Dock/MaximumSize let a narrow window constrain width without clipping the button.
    Friend Shared Function NavigationAction(caption As String) As Button
        Dim button As Button = Action(caption)
        button.AutoSize = False
        button.Size = New Size(NavigationWidth, NavigationHeight)
        button.MaximumSize = button.Size
        Return button
    End Function

    'Creates a shared font label for text on the simplified pages.
    Friend Shared Function Caption(text As String) As Label
        Return New Label With {.Text = text, .Font = Body, .ForeColor = Navy,
            .Dock = DockStyle.Fill, .AutoSize = True, .Margin = New Padding(8, 3, 8, 3),
            .TextAlign = ContentAlignment.MiddleLeft}
    End Function

    'Walks the control tree and applies the shared button appearance.
    Friend Shared Sub StyleButtons(parent As Control)
        For Each control As Control In parent.Controls
            Dim button As Button = TryCast(control, Button)
            If button IsNot Nothing Then
                SkyPresentation.StyleButton(button)
            End If
            If control.HasChildren Then StyleButtons(control)
        Next
    End Sub
End Class
