Option Strict On
Option Explicit On
Imports System.IO

'Independent implementation; no external library/runtime dependency.
'Reference: SkanderNET/Figures/RacePackFigure.cs and Data/TrophyVillain.cs.
'The serialized struct puts CapturedVillains at logical 0x10 (block 09/25 +0).
'Runes' table has an inconsistent +4 block-offset cell; see TROPHIES.md.
Friend NotInheritable Class TrophySession
    Private ReadOnly raw As Byte()
    Private ReadOnly record As Byte()
    Private ReadOnly activeArea As Integer
    Private ReadOnly blank As Boolean
    Friend ReadOnly Property TrophyId As Integer
    Friend ReadOnly Property TrophyName As String
    Friend ReadOnly Property CapturedVillains As Integer
    Friend ReadOnly Property CanWrite As Boolean
    Friend ReadOnly Property Notice As String

    Friend ReadOnly Property Original As Byte()
        Get
            Return DirectCast(raw.Clone(), Byte())
        End Get
    End Property

    Friend ReadOnly Property Selection As Integer
        Get
            Return CapturedVillains And TrophyCatalog.EditableMask(TrophyId)
        End Get
    End Property

    Friend Sub New(bytes As Byte())
        FigureData.ValidateTag(bytes)
        raw = DirectCast(bytes.Clone(), Byte())
        TrophyId = FigureData.Word(raw, &H10)
        If TrophyId < 3500 OrElse TrophyId > 3503 OrElse raw(&H12) <> 0 OrElse raw(&H13) <> 0 OrElse
            FigureData.Word(raw, &H1C) <> &H4000 Then
            Throw New InvalidDataException("Place a SuperChargers Land, Sky, Sea or Kaos Trophy on the portal.")
        End If
        TrophyName = TrophyCatalog.TrophyName(TrophyId)
        If TrophyId = 3503 Then
            Notice = "Kaos is unlocked automatically when his trophy is scanned in-game. No unlock data needs editing."
            Return
        End If
        Dim candidates As New List(Of Tuple(Of Boolean, Byte(), Byte(), Boolean, Boolean))()
        For Each encrypted As Boolean In New Boolean() {True, False}
            Dim a As Byte() = ReadRecord(raw, 0, encrypted)
            Dim b As Byte() = ReadRecord(raw, 1, encrypted)
            Dim validA As Boolean = ValidRecord(a), validB As Boolean = ValidRecord(b)
            If validA OrElse validB Then candidates.Add(Tuple.Create(encrypted, a, b, validA, validB))
        Next
        If candidates.Count = 0 Then
            'Only a completely blank payload may be initialized. Never format unknown data.
            blank = FigureData.PayloadBlocks.All(Function(block) raw.Skip(block * 16).Take(16).All(Function(v) v = 0))
            If Not blank Then
                Notice = "Neither trophy save area passed its checksums. Save the trophy in SuperChargers and read it again."
                Return
            End If
            record = New Byte(&H6F) {}
            activeArea = 1 'First save goes to area A, sequence 1.
            CanWrite = True
            Notice = "Empty trophy. Choose the villains to unlock, then Save Changes to create its first save."
            Return
        End If
        If candidates.Count <> 1 Then Throw New InvalidDataException("The trophy's save encoding is ambiguous. Read it again.")
        Dim candidate = candidates(0)
        Dim areaA = candidate.Item2, areaB = candidate.Item3
        If candidate.Item4 AndAlso candidate.Item5 Then
            If ((CInt(areaA(9)) + 1) And 255) = areaB(9) Then
                activeArea = 1
            ElseIf ((CInt(areaB(9)) + 1) And 255) = areaA(9) OrElse areaA.SequenceEqual(areaB) Then
                activeArea = 0
            Else
                Notice = "The trophy save sequences are out of sync. Save it in-game and read it again."
                Return
            End If
        Else
            activeArea = If(candidate.Item4, 0, 1)
            Notice = "Your data loaded successfully!"
            'Notice = "Using the valid save area; saving will refresh the alternate area."
        End If
        record = DirectCast(If(activeArea = 0, areaA, areaB).Clone(), Byte())
        CapturedVillains = FigureData.Word(record, &H10)
        CanWrite = candidate.Item1
        If Not CanWrite Then Notice = "This is a decrypted backup. Read the trophy from the portal before saving."
    End Sub

    Friend Function BuildSelection(selected As Integer) As Byte()
        If Not CanWrite Then Throw New InvalidOperationException(If(Notice, "Read a valid trophy first."))
        Dim mask As Integer = TrophyCatalog.EditableMask(TrophyId)
        If selected < 0 OrElse (selected And Not mask) <> 0 Then Throw New ArgumentOutOfRangeException(NameOf(selected))
        If selected = Selection AndAlso Not blank Then Return Original
        Dim edited As Byte() = DirectCast(record.Clone(), Byte())
        PutWord(edited, &H10, (CapturedVillains And Not mask) Or selected)
        edited(9) = CByte((CInt(record(9)) + 1) And 255)
        If blank Then edited(&H16) = 1 'Initial region count, matching RacePackFigure.Format.
        PutWord(edited, 10, FigureData.Crc(edited.Skip(&H40).Take(&H30).Concat(New Byte(&HDF) {}).ToArray()))
        PutWord(edited, 12, FigureData.Crc(edited.Skip(&H10).Take(&H30).ToArray()))
        PutWord(edited, 14, FigureData.Crc(edited.Take(14).Concat(New Byte() {5, 0}).ToArray()))
        Dim result As Byte() = Original
        Encode(result, MainBlocks(1 - activeArea), edited)
        If blank Then
            'Create the independent extended area only on a genuinely empty trophy.
            Dim extra(&H3F) As Byte
            extra(2) = 1
            PutWord(extra, 0, FigureData.Crc(New Byte() {6, 1}.Concat(extra.Skip(2)).ToArray()))
            Encode(result, ExtraBlocks(1 - activeArea), extra)
        End If
        Dim check As New TrophySession(result)
        If Not check.CanWrite OrElse check.Selection <> selected Then Throw New InvalidDataException("The prepared trophy save did not verify. Nothing was written.")
        Return result
    End Function

    Friend Function WriteBlocks(updated As Byte()) As Integer()
        If Not CanWrite OrElse updated Is Nothing OrElse updated.Length <> FigureData.DumpSize Then Throw New InvalidDataException("Invalid trophy save.")
        Dim check As New TrophySession(updated)
        If Not check.CanWrite OrElse check.TrophyId <> TrophyId OrElse Not BuildSelection(check.Selection).SequenceEqual(updated) Then
            Throw New InvalidDataException("The requested save changes protected or unrelated trophy data.")
        End If
        If raw.SequenceEqual(updated) Then Return New Integer() {}
        Dim main As Integer() = MainBlocks(1 - activeArea)
        Dim extra As Integer() = If(blank, ExtraBlocks(1 - activeArea), New Integer() {})
        'Payload first, independent extended header next, primary commit header last.
        Return main.Skip(1).Concat(extra.Skip(1)).Concat(extra.Take(1)).Concat(main.Take(1)).ToArray()
    End Function

    Private Shared Function MainBlocks(area As Integer) As Integer()
        Return Enumerable.Range(8 + area * 28, 9).Where(Function(b) b Mod 4 <> 3).ToArray()
    End Function

    Private Shared Function ExtraBlocks(area As Integer) As Integer()
        Return Enumerable.Range(17 + area * 28, 5).Where(Function(b) b Mod 4 <> 3).ToArray()
    End Function

    Private Shared Function ReadRecord(bytes As Byte(), area As Integer, encrypted As Boolean) As Byte()
        Dim result As New List(Of Byte)()
        For Each block As Integer In MainBlocks(area)
            Dim data As Byte() = bytes.Skip(block * 16).Take(16).ToArray()
            result.AddRange(If(encrypted, FigureData.Crypt(bytes, block, data, False), data))
        Next
        Return result.ToArray()
    End Function

    Private Sub Encode(destination As Byte(), blocks As Integer(), data As Byte())
        For i As Integer = 0 To blocks.Length - 1
            Dim encoded As Byte() = FigureData.Crypt(raw, blocks(i), data.Skip(i * 16).Take(16).ToArray(), True)
            Array.Copy(encoded, 0, destination, blocks(i) * 16, 16)
        Next
    End Sub

    Private Shared Function ValidRecord(r As Byte()) As Boolean
        Return FigureData.Word(r, 14) = FigureData.Crc(r.Take(14).Concat(New Byte() {5, 0}).ToArray()) AndAlso
            FigureData.Word(r, 12) = FigureData.Crc(r.Skip(&H10).Take(&H30).ToArray()) AndAlso
            FigureData.Word(r, 10) = FigureData.Crc(r.Skip(&H40).Take(&H30).Concat(New Byte(&HDF) {}).ToArray())
    End Function

    Private Shared Sub PutWord(bytes As Byte(), offset As Integer, value As Integer)
        bytes(offset) = CByte(value And 255)
        bytes(offset + 1) = CByte((value >> 8) And 255)
    End Sub
End Class
