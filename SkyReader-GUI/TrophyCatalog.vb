Option Strict On
Option Explicit On

'Masks follow SkanderNET's TrophyVillain flags. Each cup owns four of the flags;
'SSCR-only and other cup flags must survive an edit unchanged.
Friend NotInheritable Class TrophyVillainChoice
    Friend ReadOnly Name As String
    Friend ReadOnly ArtworkName As String
    Friend ReadOnly Mask As Integer

    Friend Sub New(name As String, artworkName As String, bit As Integer)
        Me.Name = name
        Me.ArtworkName = artworkName
        Mask = 1 << bit
    End Sub
End Class

Friend NotInheritable Class TrophyCatalog
    Private Sub New()
    End Sub

    Friend Shared Function TrophyName(id As Integer) As String
        Select Case id
            Case 3500 : Return "Sky Trophy"
            Case 3501 : Return "Land Trophy"
            Case 3502 : Return "Sea Trophy"
            Case 3503 : Return "Kaos Trophy"
            Case Else : Throw New ArgumentOutOfRangeException(NameOf(id))
        End Select
    End Function

    'Artwork names intentionally match the supplied Images/SSC_Trophies filenames.
    Friend Shared Function Choices(id As Integer) As TrophyVillainChoice()
        Select Case id
            Case 3500
                Return {New TrophyVillainChoice("Chef Pepper Jack", "Chef_Pepperjack", 10),
                    New TrophyVillainChoice("Lord Stratosfear", "Lord_Stratosfear", 11),
                    New TrophyVillainChoice("Cluck", "Capn_Cluck", 12),
                    New TrophyVillainChoice("Wolfgang", "Wolfgang", 13)}
            Case 3501
                Return {New TrophyVillainChoice("Glumshanks", "Glumshanks", 0),
                    New TrophyVillainChoice("Dragon Hunter", "Dragon_Hunter", 1),
                    New TrophyVillainChoice("Count Moneybone", "Moneybone", 2),
                    New TrophyVillainChoice("Chompy Mage", "Chompy_Mage", 3)}
            Case 3502
                Return {New TrophyVillainChoice("Mesmeralda", "Mesmerelda", 5),
                    New TrophyVillainChoice("Captain Frightbeard", "Dreadbeard", 6),
                    New TrophyVillainChoice("Golden Queen", "Golden_Queen", 7),
                    New TrophyVillainChoice("Spellslamzer", "Spell_Slamzer", 8)}
            Case 3503
                Return {New TrophyVillainChoice("Kaos", "Kaos", 0)}
            Case Else
                Throw New ArgumentOutOfRangeException(NameOf(id))
        End Select
    End Function

    Friend Shared Function EditableMask(id As Integer) As Integer
        If id = 3503 Then Return 0
        Return Choices(id).Aggregate(0, Function(mask, choice) mask Or choice.Mask)
    End Function
End Class
