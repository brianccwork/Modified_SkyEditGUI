Option Strict On
Option Explicit On
Imports System.Threading

Public Class frmTrophyModifier
    Inherits Form

    Private session As TrophySession
    Private busy As Boolean
    Private updating As Boolean
    Private ReadOnly page As New SkyLayoutPanel()
    Private ReadOnly editor As New SkyCardLayout()
    Private ReadOnly artwork As New FigureArtwork()
    Private ReadOnly connectButton As Button = SimpleUi.NavigationAction("Connect portal")
    Private ReadOnly readButton As Button = SimpleUi.NavigationAction("Read trophy")
    Private ReadOnly backButton As Button = SimpleUi.NavigationAction("Back")
    Private ReadOnly saveButton As Button = SimpleUi.Action("Save Changes")
    Private ReadOnly summary As Label = SimpleUi.Caption("Place one trophy on the portal, then select Read trophy.")
    Private ReadOnly selectionLabel As Label = SimpleUi.Caption("Read a Land, Sky or Sea Trophy to choose its villains.")
    Private ReadOnly status As Label = SimpleUi.Caption("Only non-Xbox portals are supported. For connection issues, use Help Portal on the main menu.")
    Private ReadOnly picture As New SkyPortalPreview With {.Dock = DockStyle.Fill, .BackColor = Color.Transparent, .AnchorFigureToPortal = True}
    Private ReadOnly waiting As PictureBox = SkyDecor.Badge("Waiting.ico")
    Private ReadOnly selectors As New SkyLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 2, .BackColor = Color.Transparent}
    Private ReadOnly cards As New List(Of TrophyChoiceCard)()

    Public Sub New()
        Text = "Trophies - Villain Workshop"
        Name = "frmTrophyModifier"
        Font = SimpleUi.Body
        BackColor = SkyAssets.Panel
        ForeColor = SkyAssets.Ink
        BackgroundImage = SkyDecor.Asset("Shattered_Background.png")
        BackgroundImageLayout = ImageLayout.Stretch
        SkyAssets.ApplyWindowIcon(Me)
        ClientSize = New Size(1060, 900)
        MinimumSize = New Size(740, 480)
        StartPosition = FormStartPosition.CenterScreen
        AutoScaleDimensions = New SizeF(96, 96)
        AutoScaleMode = AutoScaleMode.Dpi
        AutoScroll = True
        DoubleBuffered = True
        'Fit the initial window to the monitor once; scans never resize it.
        Dim work As Rectangle = Screen.FromControl(Me).WorkingArea
        ClientSize = New Size(Math.Min(ClientSize.Width, work.Width - 48), Math.Min(ClientSize.Height, work.Height - 80))
        page.Dock = DockStyle.Top
        page.AutoSize = True : page.AutoSizeMode = AutoSizeMode.GrowAndShrink
        page.ColumnCount = 1 : page.RowCount = 4
        page.Padding = New Padding(16)
        page.BackColor = Color.Transparent
        page.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        page.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        page.RowStyles.Add(New RowStyle(SizeType.Absolute, SimpleUi.NavigationRowHeight))
        page.RowStyles.Add(New RowStyle(SizeType.Absolute, 570))
        page.RowStyles.Add(New RowStyle(SizeType.AutoSize))
        Dim title As Label = SimpleUi.Caption("Trophy Villain Workshop")
        title.Font = SimpleUi.Heading
        title.BackColor = SkyAssets.Panel
        SkyElevation.CompactTitle(title)
        page.Controls.Add(title, 0, 0)
        Dim navigation As New SkyLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 3, .BackColor = Color.Transparent}
        For i As Integer = 0 To 2
            navigation.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F / 3))
        Next
        navigation.Controls.Add(connectButton, 0, 0)
        navigation.Controls.Add(readButton, 1, 0)
        navigation.Controls.Add(backButton, 2, 0)
        page.Controls.Add(navigation, 0, 1)
        Dim content As New SkyLayoutPanel With {.Dock = DockStyle.Fill, .ColumnCount = 2, .BackColor = Color.Transparent}
        content.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 62))
        content.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 38))
        'Keep the whole left panel and its reserved rows in place before and after scans.
        editor.Dock = DockStyle.Fill
        editor.AutoSize = False
        editor.ColumnCount = 1 : editor.RowCount = 4
        editor.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        editor.Padding = New Padding(10) : editor.Margin = New Padding(6)
        editor.RowStyles.Add(New RowStyle(SizeType.Absolute, 70))
        editor.RowStyles.Add(New RowStyle(SizeType.Absolute, 70))
        editor.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        editor.RowStyles.Add(New RowStyle(SizeType.Absolute, 88))
        summary.MaximumSize = New Size(550, 0)
        selectionLabel.MaximumSize = New Size(550, 0)
        editor.Controls.Add(summary, 0, 0)
        'One font-height of whitespace separates the count from the villain selectors.
        selectionLabel.Margin = New Padding(8, 3, 8, 3 + selectionLabel.Font.Height)
        editor.Controls.Add(selectionLabel, 0, 1)
        selectors.Dock = DockStyle.Fill
        selectors.AutoSize = False
        selectors.Margin = New Padding(0)
        For i As Integer = 0 To 1
            selectors.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50))
            selectors.RowStyles.Add(New RowStyle(SizeType.Percent, 50))
        Next
        editor.Controls.Add(selectors, 0, 2)
        saveButton.Dock = DockStyle.Fill
        saveButton.Margin = New Padding(8, 10, 8, 8)
        editor.Controls.Add(saveButton, 0, 3)
        content.Controls.Add(editor, 0, 0)
        content.Controls.Add(picture, 1, 0)
        page.Controls.Add(content, 0, 2)
        Dim footer As New SkyCardLayout With {.Dock = DockStyle.Top, .AutoSize = True, .ColumnCount = 2,
            .Padding = New Padding(12), .Margin = New Padding(8)}
        footer.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        footer.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 42))
        status.MaximumSize = New Size(920, 0)
        footer.Controls.Add(status, 0, 0)
        footer.Controls.Add(waiting, 1, 0)
        page.Controls.Add(footer, 0, 3)
        Controls.Add(page)
        AddHandler connectButton.Click, AddressOf ConnectPortal
        AddHandler readButton.Click, AddressOf ReadTrophy
        AddHandler saveButton.Click, AddressOf SaveTrophy
        AddHandler backButton.Click, Sub(sender, e) Close()
        SimpleUi.StyleButtons(Me)
        RefreshActions()
    End Sub

    Private Function SelectedFlags() As Integer
        Return cards.Where(Function(c) c.Selected).Aggregate(0, Function(flags, c) flags Or c.Choice.Mask)
    End Function

    Private Sub RefreshActions()
        connectButton.Enabled = Not busy
        readButton.Enabled = Not busy AndAlso SimplePortal.IsConnected
        backButton.Enabled = Not busy
        Dim editable As Boolean = Not busy AndAlso SimplePortal.IsConnected AndAlso session IsNot Nothing AndAlso session.CanWrite
        For Each card As TrophyChoiceCard In cards
            'Kaos has display-only controls; keep his name at the normal enabled brightness.
            card.Enabled = editable OrElse (session IsNot Nothing AndAlso session.TrophyId = 3503)
        Next
        saveButton.Enabled = editable
        waiting.Visible = busy
        'Only content and editability change; no panel, row or button is collapsed.
        selectors.Visible = True
        selectionLabel.Visible = True
        saveButton.Visible = True
    End Sub

    Private Sub ConnectPortal(sender As Object, e As EventArgs)
        ClearSession()
        Try
            Dim connected As Boolean = SimplePortal.Connect()
            SkySounds.Play(If(connected, SkySounds.ConnectPortal, SkySounds.ConnectPortalFail))
            status.Text = If(connected, "Portal connected. Place one trophy on it and select Read trophy.",
                "Portal not found. Only non-Xbox portals are compatible. Follow the Zadig instructions in Help Portal.")
        Catch ex As Exception
            Failure(ex, SkySounds.ConnectPortalFail)
        End Try
        RefreshActions()
    End Sub

    Private Async Sub ReadTrophy(sender As Object, e As EventArgs)
        If busy Then Return
        ClearSession()
        busy = True : status.Text = "Reading trophy. Keep it on the portal." : RefreshActions()
        Try
            Using timeout As New CancellationTokenSource(TimeSpan.FromSeconds(40))
                Dim bytes As Byte() = Await SimplePortal.ReadFigureAsync(timeout.Token)
                Dim identity As New ScannedFigureInfo(bytes)
                If identity.Matches(FigureEditorKind.Trophies) Then
                    ShowSession(New TrophySession(bytes))
                    SkySounds.Play(If(session.CanWrite OrElse session.TrophyId = 3503, SkySounds.SuccessfulRead, SkySounds.ProblemNoticeRead))
                Else
                    summary.Text = "Loaded: " & identity.FigureName
                    status.Text = identity.ReadOnlyMessage
                    SetPreview(Nothing)
                    SkySounds.Play(If(identity.IsKnown, SkySounds.SuccessfulRead, SkySounds.ProblemNoticeRead))
                End If
            End Using
        Catch ex As Exception
            Failure(ex)
        Finally
            busy = False : RefreshActions()
        End Try
    End Sub

    Private Sub ShowSession(value As TrophySession)
        updating = True
        ClearCards()
        session = value
        summary.Text = value.TrophyName & vbCrLf & If(value.TrophyId = 3503, "Kaos is always unlocked.", "Choose any combination of villains below.")
        For Each choice As TrophyVillainChoice In TrophyCatalog.Choices(value.TrophyId)
            Dim card As New TrophyChoiceCard(choice, artwork.Load("Trophy Villains", choice.ArtworkName), value.TrophyId = 3503, DeviceDpi / 96.0F)
            card.Selected = value.TrophyId = 3503 OrElse (value.Selection And choice.Mask) <> 0
            AddHandler card.SelectionChanged, AddressOf SelectionChanged
            selectors.Controls.Add(card, cards.Count Mod 2, cards.Count \ 2)
            If value.TrophyId = 3503 Then
                selectors.SetColumnSpan(card, 2)
                selectors.SetRowSpan(card, 2)
                card.Dock = DockStyle.None
                card.Anchor = AnchorStyles.None
                card.MinimumSize = New Size(CInt(200 * DeviceDpi / 96.0F), CInt(140 * DeviceDpi / 96.0F))
            End If
            cards.Add(card)
        Next
        status.Text = If(String.IsNullOrEmpty(value.Notice), "Trophy loaded. Toggle the villains you want unlocked, then select Save Changes.", value.Notice)
        SetPreview(artwork.Load("Trophies", value.TrophyName))
        updating = False
        UpdateSelectionLabel()
        RefreshActions()
    End Sub

    Private Sub UpdateSelectionLabel()
        If session Is Nothing Then Return
        selectionLabel.Text = If(session.TrophyId = 3503, "Included with this trophy; no edits needed.",
            cards.Where(Function(c) c.Selected).Count().ToString() & " of 4 unlocked. Use the checkboxes to change them.")
    End Sub

    Private Sub SelectionChanged(sender As Object, e As EventArgs)
        If updating Then Return
        UpdateSelectionLabel()
        status.Text = "Selection changed. Select Save Changes to write these unlocks to the trophy."
    End Sub

    Private Async Sub SaveTrophy(sender As Object, e As EventArgs)
        If busy OrElse session Is Nothing OrElse Not session.CanWrite Then Return
        busy = True : RefreshActions()
        Try
            Dim updated As Byte() = session.BuildSelection(SelectedFlags())
            status.Text = "Writing and verifying the trophy. Keep it on the portal."
            Using timeout As New CancellationTokenSource(TimeSpan.FromSeconds(60))
                Dim saved As Byte() = Await SimplePortal.SaveTrophyAsync(session.Original, updated, timeout.Token)
                ShowSession(New TrophySession(saved))
            End Using
            status.Text = "Trophy saved and verified. " & cards.Where(Function(c) c.Selected).Count().ToString() & " of 4 villains unlocked."
            SkySounds.Play(SkySounds.SaveChanges)
        Catch ex As Exception
            Failure(ex)
        Finally
            busy = False : RefreshActions()
        End Try
    End Sub

    Private Sub SetPreview(value As Image)
        Dim old As Image = picture.Image
        picture.Image = value
        If old IsNot Nothing Then old.Dispose()
    End Sub

    Private Sub ClearCards()
        selectors.Controls.Clear()
        For Each card As TrophyChoiceCard In cards
            card.Dispose()
        Next
        cards.Clear()
    End Sub

    Private Sub ClearSession()
        session = Nothing
        ClearCards()
        summary.Text = "No trophy loaded. Read a trophy before editing."
        selectionLabel.Text = "Read a Land, Sky or Sea Trophy to choose its villains."
        SetPreview(Nothing)
        RefreshActions()
    End Sub

    Private Sub Failure(ex As Exception, Optional sound As String = SkySounds.ProblemNoticeRead)
        SkySounds.Play(sound)
        ClearSession()
        status.Text = If(TypeOf ex Is OperationCanceledException, "The portal timed out. Reconnect and read the trophy again.", ex.Message)
        FigureWarnings.ShowWarning(Me, "Trophy operation interrupted", status.Text)
    End Sub

    Protected Overrides Sub OnFormClosing(e As FormClosingEventArgs)
        If busy Then
            e.Cancel = True
            status.Text = "Please wait for the portal operation to finish."
        Else
            ClearSession()
            SimplePortal.Disconnect()
        End If
        MyBase.OnFormClosing(e)
    End Sub
End Class

'Plain, transparent selector: centered name over portrait-left / native checkbox-right.
Friend NotInheritable Class TrophyChoiceCard
    Inherits SkyLayoutPanel
    Friend ReadOnly Choice As TrophyVillainChoice
    Private ReadOnly portrait As TrophyPortrait
    Private ReadOnly toggle As New CheckBox With {.AutoSize = True, .Anchor = AnchorStyles.Left,
        .Appearance = Appearance.Normal, .UseVisualStyleBackColor = True, .Margin = New Padding(6)}
    Private ReadOnly included As Boolean
    Private synchronizing As Boolean
    Friend Event SelectionChanged As EventHandler

    Friend Sub New(choice As TrophyVillainChoice, image As Image, Optional isKaos As Boolean = False, Optional scale As Single = 1.0F)
        Me.Choice = choice
        included = isKaos
        Dock = DockStyle.Top
        AutoSize = True : AutoSizeMode = AutoSizeMode.GrowAndShrink
        BackColor = Color.Transparent
        ColumnCount = If(isKaos, 1, 2) : RowCount = 2
        Padding = New Padding(0) : Margin = New Padding(6, 6, 6, 4)
        If isKaos Then
            ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        Else
            ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 108 * scale))
            ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        End If
        RowStyles.Add(New RowStyle(SizeType.AutoSize))
        RowStyles.Add(New RowStyle(SizeType.AutoSize))
        Dim name As Label = SimpleUi.Caption(choice.Name)
        name.TextAlign = ContentAlignment.MiddleCenter
        name.Margin = New Padding(0, 0, 0, 4)
        Controls.Add(name, 0, 0)
        SetColumnSpan(name, ColumnCount)
        portrait = New TrophyPortrait(image) With {.Size = New Size(CInt(100 * scale), CInt(100 * scale)),
            .Margin = New Padding(0, 2, 6, 2), .Anchor = If(isKaos, AnchorStyles.None, AnchorStyles.Left),
            .AccessibleName = choice.Name}
        Controls.Add(portrait, 0, 1)
        If Not isKaos Then
            toggle.Font = SimpleUi.Body
            toggle.Cursor = Cursors.Hand
            Controls.Add(toggle, 1, 1)
            AddHandler toggle.CheckedChanged, AddressOf CheckedChanged
        End If
        Selected = isKaos
    End Sub

    Friend Property Selected As Boolean
        Get
            Return included OrElse toggle.Checked
        End Get
        Set(value As Boolean)
            synchronizing = True
            toggle.Checked = value
            UpdateCaption()
            synchronizing = False
        End Set
    End Property

    Private Sub UpdateCaption()
        toggle.Text = If(toggle.Checked, "Unlocked", "Locked")
        toggle.AccessibleName = Choice.Name & ", " & toggle.Text
        toggle.AccessibleDescription = "Check to unlock this villain. Multiple villains can be unlocked."
    End Sub

    Private Sub CheckedChanged(sender As Object, e As EventArgs)
        UpdateCaption()
        If synchronizing Then Return
        SkySounds.PlayRandomButton()
        RaiseEvent SelectionChanged(Me, EventArgs.Empty)
    End Sub
End Class

'Owns one detached artwork image and clips it into a circle, without a card or border.
Friend NotInheritable Class TrophyPortrait
    Inherits Control
    Private artwork As Image

    Friend Sub New(image As Image)
        artwork = image
        SetStyle(ControlStyles.SupportsTransparentBackColor Or ControlStyles.UserPaint Or
            ControlStyles.AllPaintingInWmPaint Or ControlStyles.OptimizedDoubleBuffer, True)
        BackColor = Color.Transparent
        TabStop = False
    End Sub

    Protected Overrides Sub OnPaint(e As PaintEventArgs)
        MyBase.OnPaint(e)
        If artwork Is Nothing OrElse Width < 1 OrElse Height < 1 Then Return
        Dim side As Integer = Math.Min(Width, Height)
        Dim bounds As New Rectangle((Width - side) \ 2, (Height - side) \ 2, side, side)
        Dim state As Drawing2D.GraphicsState = e.Graphics.Save()
        Try
            e.Graphics.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
            e.Graphics.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic
            Using circle As New Drawing2D.GraphicsPath()
                circle.AddEllipse(bounds)
                e.Graphics.SetClip(circle)
                Dim ratio As Single = Math.Min(CSng(side) / artwork.Width, CSng(side) / artwork.Height)
                Dim w As Single = artwork.Width * ratio, h As Single = artwork.Height * ratio
                e.Graphics.DrawImage(artwork, bounds.Left + (side - w) / 2, bounds.Top + (side - h) / 2, w, h)
            End Using
        Finally
            e.Graphics.Restore(state)
        End Try
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing AndAlso artwork IsNot Nothing Then
            artwork.Dispose()
            artwork = Nothing
        End If
        MyBase.Dispose(disposing)
    End Sub
End Class
