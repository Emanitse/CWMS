Imports System.Data.SqlClient
Imports System.Data.Sql
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Imaging
Imports System.IO
Imports System.Linq
Imports System.Runtime.InteropServices
Imports System.Text.RegularExpressions
Imports System.Windows.Forms
Imports QRCoder

Public Class Customer_add
    Private Enum VehicleIdMode
        DefaultPlate
        TwoWheelPlate       ' AAA111 (6 chars: 3 letters + 3 digits)
        TwoWheelMvFile      ' 0000-0000000 (11 digits)
        FourWheelPlate      ' AAA1111 (7 chars: 3 letters + 4 digits)
        TemporaryPlate      ' AA1111 (6 chars: 2 letters + 4 digits)
    End Enum

    Private Const MinFirstNameLength As Integer = 2
    Private Const MinMiddleNameLength As Integer = 1
    Private Const MinLastNameLength As Integer = 2
    Private Const MinExtensionLength As Integer = 2
    Private Const MinVehicleModelLength As Integer = 2
    Private Const MinVehicleColorLength As Integer = 3

    Private isFormatting As Boolean = False
    Private isLoadingVehicle As Boolean = False
    Private currentIdMode As VehicleIdMode = VehicleIdMode.DefaultPlate
    Private blurOverlay As BlurOverlayForm

    <DllImport("user32.dll", SetLastError:=True)>
    Private Shared Function SetWindowPos(hWnd As IntPtr,
                                         hWndInsertAfter As IntPtr,
                                         X As Integer,
                                         Y As Integer,
                                         cx As Integer,
                                         cy As Integer,
                                         uFlags As UInteger) As Boolean
    End Function

    Private Shared ReadOnly HWND_TOP As IntPtr = IntPtr.Zero
    Private Const SWP_NOSIZE As UInteger = &H1
    Private Const SWP_NOMOVE As UInteger = &H2
    Private Const SWP_NOACTIVATE As UInteger = &H10

    Private NotInheritable Class BlurOverlayForm
        Inherits Form

        Public Sub New(targetBounds As Rectangle,
                       Optional scaleDivisor As Integer = 6,
                       Optional overlayTint As Color = Nothing)
            Dim divisor As Integer = Math.Max(2, scaleDivisor)
            Dim tint As Color = If(overlayTint = Color.Empty, Color.FromArgb(75, 15, 23, 42), overlayTint)

            Dim w As Integer = Math.Max(1, targetBounds.Width)
            Dim h As Integer = Math.Max(1, targetBounds.Height)

            Dim snap As New Bitmap(w, h)
            Using gScreen As Graphics = Graphics.FromImage(snap)
                gScreen.CopyFromScreen(targetBounds.Location, Point.Empty, New Size(w, h))
            End Using

            Dim smallW As Integer = Math.Max(1, w \ divisor)
            Dim smallH As Integer = Math.Max(1, h \ divisor)
            Dim blurred As New Bitmap(w, h)

            Using smallBmp As New Bitmap(smallW, smallH)
                Using gSmall As Graphics = Graphics.FromImage(smallBmp)
                    gSmall.InterpolationMode = InterpolationMode.HighQualityBilinear
                    gSmall.DrawImage(snap, 0, 0, smallW, smallH)
                End Using

                Using gBlur As Graphics = Graphics.FromImage(blurred)
                    gBlur.InterpolationMode = InterpolationMode.HighQualityBicubic
                    gBlur.DrawImage(smallBmp, 0, 0, blurred.Width, blurred.Height)

                    Using dimBrush As New SolidBrush(tint)
                        gBlur.FillRectangle(dimBrush, 0, 0, blurred.Width, blurred.Height)
                    End Using
                End Using
            End Using

            snap.Dispose()

            Me.FormBorderStyle = FormBorderStyle.None
            Me.ShowInTaskbar = False
            Me.StartPosition = FormStartPosition.Manual
            Me.Location = targetBounds.Location
            Me.Size = New Size(w, h)
            Me.TopMost = False
            Me.Enabled = False
            Me.BackgroundImage = blurred
            Me.BackgroundImageLayout = ImageLayout.Stretch
        End Sub

        Protected Overrides ReadOnly Property ShowWithoutActivation As Boolean
            Get
                Return True
            End Get
        End Property
    End Class

    Private Function ResolveTargetPanel1() As Control
        Dim dashForm As Dashboard = Application.OpenForms().OfType(Of Dashboard)().FirstOrDefault()
        If dashForm IsNot Nothing AndAlso Not dashForm.IsDisposed Then
            Dim foundInDash = dashForm.Controls.Find("Panel1", True).FirstOrDefault()
            If foundInDash IsNot Nothing AndAlso Not foundInDash.IsDisposed Then
                Return foundInDash
            End If
        End If

        If Me.Owner IsNot Nothing AndAlso Not Me.Owner.IsDisposed Then
            Dim foundInOwner = Me.Owner.Controls.Find("Panel1", True).FirstOrDefault()
            If foundInOwner IsNot Nothing AndAlso Not foundInOwner.IsDisposed Then
                Return foundInOwner
            End If
        End If

        Return Nothing
    End Function

    Private Function ResolveBackdropBounds() As Rectangle
        Dim p1 As Control = ResolveTargetPanel1()
        If p1 IsNot Nothing AndAlso p1.Visible AndAlso p1.Width > 0 AndAlso p1.Height > 0 Then
            Return p1.RectangleToScreen(p1.ClientRectangle)
        End If

        If Me.Owner IsNot Nothing AndAlso Not Me.Owner.IsDisposed Then
            Return New Rectangle(Me.Owner.PointToScreen(Point.Empty), Me.Owner.ClientSize)
        End If

        Dim dashForm As Dashboard = Application.OpenForms().OfType(Of Dashboard)().FirstOrDefault()
        If dashForm IsNot Nothing AndAlso Not dashForm.IsDisposed Then
            Return New Rectangle(dashForm.PointToScreen(Point.Empty), dashForm.ClientSize)
        End If

        Return Screen.FromRectangle(Me.Bounds).Bounds
    End Function

    Private Sub SyncBackdropZOrder()
        If blurOverlay IsNot Nothing AndAlso Not blurOverlay.IsDisposed AndAlso
           blurOverlay.IsHandleCreated AndAlso Me.IsHandleCreated Then
            SetWindowPos(Me.Handle, HWND_TOP, 0, 0, 0, 0,
                         SWP_NOMOVE Or SWP_NOSIZE Or SWP_NOACTIVATE)
            SetWindowPos(blurOverlay.Handle, Me.Handle, 0, 0, 0, 0,
                         SWP_NOMOVE Or SWP_NOSIZE Or SWP_NOACTIVATE)
        End If
    End Sub

    Protected Overrides Sub WndProc(ByRef m As Message)
        MyBase.WndProc(m)
        If m.Msg = &H6 OrElse m.Msg = &H47 Then
            SyncBackdropZOrder()
        End If
    End Sub

    Private Sub ShowBlurBackdrop()
        Dim targetBounds As Rectangle = ResolveBackdropBounds()

        If blurOverlay Is Nothing OrElse blurOverlay.IsDisposed Then
            Me.Opacity = 0
            Application.DoEvents()

            blurOverlay = New BlurOverlayForm(targetBounds)
            blurOverlay.Show()

            Me.Opacity = 1
        Else
            blurOverlay.Bounds = targetBounds
            If Not blurOverlay.Visible Then
                blurOverlay.Show()
            End If
        End If

        SyncBackdropZOrder()
        Me.Activate()
    End Sub

    Private Sub CloseBlurBackdrop()
        If blurOverlay IsNot Nothing Then
            If Not blurOverlay.IsDisposed Then
                If blurOverlay.BackgroundImage IsNot Nothing Then
                    Dim img As Image = blurOverlay.BackgroundImage
                    blurOverlay.BackgroundImage = Nothing
                    img.Dispose()
                End If
                blurOverlay.Close()
                blurOverlay.Dispose()
            End If
            blurOverlay = Nothing
        End If
    End Sub

    ' Custom dialog showing only the allowed choices for 2 wheels or 4 wheels
    Private NotInheritable Class VehicleIdDialog
        Inherits Form

        Public ReadOnly Property SelectedMode As VehicleIdMode

        Public Sub New(vehicleType As String, currentMode As VehicleIdMode)
            _SelectedMode = currentMode

            Dim isTwoWheels As Boolean = String.Equals(vehicleType.Trim(), "2 wheels", StringComparison.OrdinalIgnoreCase)

            Me.Text = If(isTwoWheels, "2 Wheels", "4 Wheels")
            Me.FormBorderStyle = FormBorderStyle.FixedDialog
            Me.StartPosition = FormStartPosition.CenterParent
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.ShowInTaskbar = False
            Me.BackColor = Color.White

            Dim lblTitle As New Label() With {
                .Text = If(isTwoWheels,
                           "Choose the plate format for this 2-wheel vehicle:",
                           "Choose the plate format for this 4-wheel vehicle:"),
                .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold),
                .ForeColor = Color.FromArgb(30, 41, 59),
                .Location = New Point(20, 14),
                .Size = New Size(430, 22)
            }

            If isTwoWheels Then
                Me.ClientSize = New Size(470, 186)

                Dim pnlPlateOption As New Panel() With {
                    .Location = New Point(20, 44),
                    .Size = New Size(430, 38),
                    .BackColor = Color.FromArgb(248, 250, 252),
                    .BorderStyle = BorderStyle.FixedSingle
                }
                pnlPlateOption.Controls.Add(New Label() With {
                    .Text = "Plate Number     •  Format: AAA111",
                    .Font = New Font("Segoe UI", 8.75F),
                    .ForeColor = Color.FromArgb(51, 65, 85),
                    .Location = New Point(10, 10),
                    .AutoSize = True
                })

                Dim pnlMvOption As New Panel() With {
                    .Location = New Point(20, 88),
                    .Size = New Size(430, 38),
                    .BackColor = Color.FromArgb(248, 250, 252),
                    .BorderStyle = BorderStyle.FixedSingle
                }
                pnlMvOption.Controls.Add(New Label() With {
                    .Text = "MV File Number  •  Format: 0000-0000000",
                    .Font = New Font("Segoe UI", 8.75F),
                    .ForeColor = Color.FromArgb(51, 65, 85),
                    .Location = New Point(10, 10),
                    .AutoSize = True
                })

                Dim btnPlate As New Button() With {
                    .Text = "Plate Number",
                    .Font = New Font("Segoe UI", 8.75F, FontStyle.Bold),
                    .BackColor = Color.DarkGreen,
                    .ForeColor = Color.White,
                    .FlatStyle = FlatStyle.Flat,
                    .Size = New Size(208, 34),
                    .Location = New Point(20, 136)
                }
                btnPlate.FlatAppearance.BorderSize = 0
                AddHandler btnPlate.Click, Sub()
                                               _SelectedMode = VehicleIdMode.TwoWheelPlate
                                               Me.DialogResult = DialogResult.OK
                                               Me.Close()
                                           End Sub

                Dim btnMvFile As New Button() With {
                    .Text = "MV File Number",
                    .Font = New Font("Segoe UI", 8.75F, FontStyle.Bold),
                    .BackColor = Color.RoyalBlue,
                    .ForeColor = Color.White,
                    .FlatStyle = FlatStyle.Flat,
                    .Size = New Size(214, 34),
                    .Location = New Point(236, 136)
                }
                btnMvFile.FlatAppearance.BorderSize = 0
                AddHandler btnMvFile.Click, Sub()
                                                _SelectedMode = VehicleIdMode.TwoWheelMvFile
                                                Me.DialogResult = DialogResult.OK
                                                Me.Close()
                                            End Sub

                Me.Controls.AddRange({lblTitle, pnlPlateOption, pnlMvOption, btnPlate, btnMvFile})
                Me.AcceptButton = btnPlate
            Else
                Me.ClientSize = New Size(470, 276)

                Dim pnlFourWheelOption As New Panel() With {
                    .Location = New Point(20, 44),
                    .Size = New Size(430, 36),
                    .BackColor = Color.FromArgb(248, 250, 252),
                    .BorderStyle = BorderStyle.FixedSingle
                }
                pnlFourWheelOption.Controls.Add(New Label() With {
                    .Text = "Plate Number      •  Format: AAA1111",
                    .Font = New Font("Segoe UI", 8.75F),
                    .ForeColor = Color.FromArgb(51, 65, 85),
                    .Location = New Point(10, 9),
                    .AutoSize = True
                })

                Dim pnlMvOption As New Panel() With {
                    .Location = New Point(20, 84),
                    .Size = New Size(430, 36),
                    .BackColor = Color.FromArgb(248, 250, 252),
                    .BorderStyle = BorderStyle.FixedSingle
                }
                pnlMvOption.Controls.Add(New Label() With {
                    .Text = "MV File Number  •  Format: 0000-0000000",
                    .Font = New Font("Segoe UI", 8.75F),
                    .ForeColor = Color.FromArgb(51, 65, 85),
                    .Location = New Point(10, 9),
                    .AutoSize = True
                })

                Dim pnlTempOption As New Panel() With {
                    .Location = New Point(20, 124),
                    .Size = New Size(430, 36),
                    .BackColor = Color.FromArgb(248, 250, 252),
                    .BorderStyle = BorderStyle.FixedSingle
                }
                pnlTempOption.Controls.Add(New Label() With {
                    .Text = "Temporary Plate / Conduction Sticker  •  Format: AA1111",
                    .Font = New Font("Segoe UI", 8.75F),
                    .ForeColor = Color.FromArgb(51, 65, 85),
                    .Location = New Point(10, 9),
                    .AutoSize = True
                })

                Dim btnFourWheel As New Button() With {
                    .Text = "Plate Number",
                    .Font = New Font("Segoe UI", 8.75F, FontStyle.Bold),
                    .BackColor = Color.DarkGreen,
                    .ForeColor = Color.White,
                    .FlatStyle = FlatStyle.Flat,
                    .Size = New Size(208, 34),
                    .Location = New Point(20, 174)
                }
                btnFourWheel.FlatAppearance.BorderSize = 0
                AddHandler btnFourWheel.Click, Sub()
                                                   _SelectedMode = VehicleIdMode.FourWheelPlate
                                                   Me.DialogResult = DialogResult.OK
                                                   Me.Close()
                                               End Sub

                Dim btnMvFile As New Button() With {
                    .Text = "MV File Number",
                    .Font = New Font("Segoe UI", 8.75F, FontStyle.Bold),
                    .BackColor = Color.RoyalBlue,
                    .ForeColor = Color.White,
                    .FlatStyle = FlatStyle.Flat,
                    .Size = New Size(214, 34),
                    .Location = New Point(236, 174)
                }
                btnMvFile.FlatAppearance.BorderSize = 0
                AddHandler btnMvFile.Click, Sub()
                                                _SelectedMode = VehicleIdMode.TwoWheelMvFile
                                                Me.DialogResult = DialogResult.OK
                                                Me.Close()
                                            End Sub

                Dim btnTempPlate As New Button() With {
                    .Text = "Temporary Plate / Conduction Sticker",
                    .Font = New Font("Segoe UI", 8.75F, FontStyle.Bold),
                    .BackColor = Color.FromArgb(180, 83, 9),
                    .ForeColor = Color.White,
                    .FlatStyle = FlatStyle.Flat,
                    .Size = New Size(430, 34),
                    .Location = New Point(20, 216)
                }
                btnTempPlate.FlatAppearance.BorderSize = 0
                AddHandler btnTempPlate.Click, Sub()
                                                   _SelectedMode = VehicleIdMode.TemporaryPlate
                                                   Me.DialogResult = DialogResult.OK
                                                   Me.Close()
                                               End Sub

                Me.Controls.AddRange({
                    lblTitle, pnlFourWheelOption, pnlMvOption, pnlTempOption,
                    btnFourWheel, btnMvFile, btnTempPlate
                })
                Me.AcceptButton = btnFourWheel
            End If
        End Sub
    End Class

    Private Function PromptVehicleIdMode(vehicleType As String, defaultMode As VehicleIdMode) As VehicleIdMode
        Using dlg As New VehicleIdDialog(vehicleType, defaultMode)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Return dlg.SelectedMode
            End If
        End Using
        Return defaultMode
    End Function

    Private Function IsAllowedCharForField(ch As Char, fieldMode As String) As Boolean
        If Char.IsControl(ch) Then Return True

        Select Case fieldMode
            Case "Name"
                Return Char.IsLetter(ch) OrElse ch = " "c OrElse ch = "-"c OrElse ch = "'"c
            Case "LastName"
                Return Char.IsLetter(ch) OrElse ch = " "c OrElse ch = "-"c OrElse ch = "'"c OrElse ch = "."c
            Case "Model"
                Return Char.IsLetterOrDigit(ch) OrElse ch = " "c OrElse ch = "-"c OrElse ch = "/"c
            Case "Color"
                Return Char.IsLetter(ch) OrElse ch = " "c
            Case "Phone"
                Return Char.IsDigit(ch)
            Case Else
                Return True
        End Select
    End Function

    Private Sub HandleFieldKeyPress(e As KeyPressEventArgs, fieldMode As String)
        If Not IsAllowedCharForField(e.KeyChar, fieldMode) Then
            e.Handled = True
        End If
    End Sub

    Private Function FilterAllowedChars(rawValue As String, fieldMode As String) As String
        If String.IsNullOrEmpty(rawValue) Then Return String.Empty

        Dim sb As New System.Text.StringBuilder(rawValue.Length)
        For Each ch As Char In rawValue
            If IsAllowedCharForField(ch, fieldMode) Then
                sb.Append(ch)
            End If
        Next
        Return sb.ToString()
    End Function

    ' Capitalizes the first letter of every word while preserving cursor position
    Private Function FormatCapitalizedText(rawValue As String, maxLen As Integer, Optional allowRomanNumerals As Boolean = False, Optional fieldMode As String = "") As String
        If String.IsNullOrEmpty(rawValue) Then Return String.Empty

        Dim filteredValue As String = If(String.IsNullOrEmpty(fieldMode), rawValue, FilterAllowedChars(rawValue, fieldMode))
        Dim trimmedToMax As String = If(filteredValue.Length > maxLen, filteredValue.Substring(0, maxLen), filteredValue)

        If allowRomanNumerals AndAlso Regex.IsMatch(trimmedToMax.Trim(), "^(II|III|IV|VI|VII|VIII|IX)$", RegexOptions.IgnoreCase) Then
            Return trimmedToMax.ToUpper()
        End If

        Dim chars() As Char = trimmedToMax.ToCharArray()
        Dim capitalizeNext As Boolean = True

        For i As Integer = 0 To chars.Length - 1
            If Char.IsWhiteSpace(chars(i)) OrElse chars(i) = "-"c OrElse chars(i) = "."c OrElse chars(i) = "/"c Then
                capitalizeNext = True
            ElseIf Char.IsLetter(chars(i)) Then
                If capitalizeNext Then
                    chars(i) = Char.ToUpper(chars(i))
                    capitalizeNext = False
                Else
                    chars(i) = Char.ToLower(chars(i))
                End If
            Else
                capitalizeNext = False
            End If
        Next

        Return New String(chars)
    End Function

    Private Sub ApplyCapitalizedFormatting(txt As TextBox, maxLen As Integer, Optional allowRomanNumerals As Boolean = False, Optional fieldMode As String = "")
        If isFormatting Then Return

        isFormatting = True
        Try
            Dim selStart As Integer = txt.SelectionStart
            Dim formatted As String = FormatCapitalizedText(txt.Text, maxLen, allowRomanNumerals, fieldMode)

            If txt.Text <> formatted Then
                txt.Text = formatted
                txt.SelectionStart = Math.Min(selStart, txt.Text.Length)
            End If
        Finally
            isFormatting = False
        End Try
    End Sub

    Private Function FormatContactNumber(rawValue As String) As String
        Dim digitsOnly As String = Regex.Replace(If(rawValue, String.Empty), "[^0-9]", "")

        If String.IsNullOrEmpty(digitsOnly) OrElse digitsOnly = "0" Then
            Return "09"
        ElseIf digitsOnly.StartsWith("09") Then
            ' Keep as is
        ElseIf digitsOnly.StartsWith("9") Then
            digitsOnly = "0" & digitsOnly
        ElseIf digitsOnly.StartsWith("0") Then
            digitsOnly = "09" & digitsOnly.Substring(1)
        Else
            digitsOnly = "09" & digitsOnly
        End If

        If digitsOnly.Length > 11 Then
            digitsOnly = digitsOnly.Substring(0, 11)
        End If

        Return digitsOnly
    End Function

    Private Sub EnsureContactPrefix()
        isFormatting = True
        Try
            TextBox10.Text = FormatContactNumber(TextBox10.Text)
            If TextBox10.SelectionStart < 2 Then
                TextBox10.SelectionStart = TextBox10.Text.Length
            End If
        Finally
            isFormatting = False
        End Try
    End Sub

    Private Function IsValidContactNumber() As Boolean
        Dim contact As String = TextBox10.Text.Trim()
        If String.IsNullOrEmpty(contact) Then
            MsgBox("Contact details invalid", MsgBoxStyle.Critical)
            TextBox10.Focus()
            Return False
        ElseIf Not contact.StartsWith("09") Then
            MsgBox("Contact number must start with 09", MsgBoxStyle.Critical)
            TextBox10.Focus()
            Return False
        ElseIf contact.Length <> 11 Then
            MsgBox("Contact number must be 11 digits (e.g., 09XXXXXXXXX)", MsgBoxStyle.Critical)
            TextBox10.Focus()
            Return False
        End If
        Return True
    End Function

    Private Function IsValidCustomerDetails() As Boolean
        ApplyCapitalizedFormatting(TextBox2, 30, fieldMode:="Name")
        ApplyCapitalizedFormatting(TextBox3, 25, fieldMode:="Name")
        ApplyCapitalizedFormatting(TextBox4, 30, fieldMode:="LastName")

        Dim fname As String = TextBox2.Text.Trim()
        Dim mname As String = TextBox3.Text.Trim()
        Dim lname As String = TextBox4.Text.Trim()
        Dim ext As String = If(cb_ext IsNot Nothing, cb_ext.Text.Trim(), String.Empty)

        If String.IsNullOrEmpty(fname) OrElse fname.Length < MinFirstNameLength Then
            MsgBox($"First name must be at least {MinFirstNameLength} letters.", MsgBoxStyle.Critical)
            TextBox2.Focus()
            Return False
        End If

        If String.IsNullOrEmpty(mname) OrElse mname.Length < MinMiddleNameLength Then
            MsgBox($"Middle name must be at least {MinMiddleNameLength} letter.", MsgBoxStyle.Critical)
            TextBox3.Focus()
            Return False
        End If

        If String.IsNullOrEmpty(lname) OrElse lname.Length < MinLastNameLength Then
            MsgBox($"Last name must be at least {MinLastNameLength} letters.", MsgBoxStyle.Critical)
            TextBox4.Focus()
            Return False
        End If

        If ext.Length > 0 AndAlso ext.Length < MinExtensionLength Then
            MsgBox($"Extension must be at least {MinExtensionLength} characters if provided.", MsgBoxStyle.Critical)
            cb_ext.Focus()
            Return False
        End If

        Return IsValidContactNumber()
    End Function

    Private Function IsValidVehicleDetails() As Boolean
        ApplyCapitalizedFormatting(TextBox8, 25, fieldMode:="Model")
        ApplyCapitalizedFormatting(TextBox9, 15, fieldMode:="Color")

        If Not IsValidVehicleIdentifier() Then
            Return False
        End If

        Dim modelVal As String = TextBox8.Text.Trim()
        Dim colorVal As String = TextBox9.Text.Trim()

        If String.IsNullOrEmpty(modelVal) OrElse modelVal.Length < MinVehicleModelLength OrElse Not Regex.IsMatch(modelVal, "[A-Za-z]") Then
            MsgBox($"Vehicle model must be at least {MinVehicleModelLength} characters and include letters.", MsgBoxStyle.Critical)
            TextBox8.Focus()
            Return False
        End If

        If String.IsNullOrEmpty(ComboBox1.Text.Trim()) Then
            MsgBox("Vehicle type invalid", MsgBoxStyle.Critical)
            ComboBox1.Focus()
            Return False
        End If

        If String.IsNullOrEmpty(ComboBox2.Text.Trim()) Then
            MsgBox("Vehicle size invalid", MsgBoxStyle.Critical)
            ComboBox2.Focus()
            Return False
        End If

        If String.IsNullOrEmpty(colorVal) OrElse colorVal.Length < MinVehicleColorLength Then
            MsgBox($"Vehicle color must be at least {MinVehicleColorLength} letters.", MsgBoxStyle.Critical)
            TextBox9.Focus()
            Return False
        End If

        Return True
    End Function

    Private Sub ConfigureTextBoxLimits()
        TextBox2.MaxLength = 30   ' First Name
        TextBox3.MaxLength = 25   ' Middle Name
        TextBox4.MaxLength = 30   ' Last Name
        TextBox10.MaxLength = 11  ' Contact Number (09XXXXXXXXX)
        TextBox8.MaxLength = 25   ' Vehicle Model
        TextBox9.MaxLength = 15   ' Vehicle Color

        ' Rec Number must never be editable
        TextBox6.ReadOnly = True
        TextBox6.Enabled = False
        TextBox6.TabStop = False
    End Sub

    Private Function FormatCodeInput(rawValue As String) As String
        If String.IsNullOrEmpty(rawValue) Then Return String.Empty

        ' 1. First 3 positions: keep only letters, convert to uppercase
        Dim firstRaw As String = rawValue.Substring(0, Math.Min(3, rawValue.Length))
        Dim lettersOnly As String = Regex.Replace(firstRaw, "[^A-Za-z]", "").ToUpper()

        ' 2. Remaining positions (from index 3 onward): keep only digits, max 4 digits
        Dim secondRaw As String = If(rawValue.Length > 3, rawValue.Substring(3), String.Empty)
        Dim digitsOnly As String = Regex.Replace(secondRaw, "[^0-9]", "")
        digitsOnly = digitsOnly.Substring(0, Math.Min(4, digitsOnly.Length))

        Return lettersOnly & digitsOnly
    End Function

    Private Function FormatTwoWheelPlate(rawValue As String) As String
        If String.IsNullOrEmpty(rawValue) Then Return String.Empty

        ' 3 letters + 3 digits = 6 characters (AAA111)
        Dim firstPart As String = rawValue.Substring(0, Math.Min(3, rawValue.Length))
        Dim letters As String = Regex.Replace(firstPart, "[^A-Za-z]", "").ToUpper()

        Dim restPart As String = If(rawValue.Length > 3, rawValue.Substring(3), String.Empty)
        Dim digits As String = Regex.Replace(restPart, "[^0-9]", "")
        digits = digits.Substring(0, Math.Min(3, digits.Length))

        Return letters & digits
    End Function

    Private Function FormatFourWheelPlate(rawValue As String) As String
        If String.IsNullOrEmpty(rawValue) Then Return String.Empty

        ' 3 letters + 4 digits = 7 characters (AAA1111)
        Dim firstPart As String = rawValue.Substring(0, Math.Min(3, rawValue.Length))
        Dim letters As String = Regex.Replace(firstPart, "[^A-Za-z]", "").ToUpper()

        Dim restPart As String = If(rawValue.Length > 3, rawValue.Substring(3), String.Empty)
        Dim digits As String = Regex.Replace(restPart, "[^0-9]", "")
        digits = digits.Substring(0, Math.Min(4, digits.Length))

        Return letters & digits
    End Function

    Private Function FormatTemporaryPlate(rawValue As String) As String
        If String.IsNullOrEmpty(rawValue) Then Return String.Empty

        ' 2 letters + 4 digits = 6 characters (AA1111)
        Dim firstPart As String = rawValue.Substring(0, Math.Min(2, rawValue.Length))
        Dim letters As String = Regex.Replace(firstPart, "[^A-Za-z]", "").ToUpper()

        Dim restPart As String = If(rawValue.Length > 2, rawValue.Substring(2), String.Empty)
        Dim digits As String = Regex.Replace(restPart, "[^0-9]", "")
        digits = digits.Substring(0, Math.Min(4, digits.Length))

        Return letters & digits
    End Function

    Private Function FormatMvFileNumber(rawValue As String) As String
        If String.IsNullOrEmpty(rawValue) Then Return String.Empty

        ' Keep digits only, up to 11 digits (0000 + 0000000)
        Dim digitsOnly As String = Regex.Replace(rawValue, "[^0-9]", "")
        digitsOnly = digitsOnly.Substring(0, Math.Min(11, digitsOnly.Length))

        If digitsOnly.Length <= 4 Then
            Return digitsOnly
        Else
            Return digitsOnly.Substring(0, 4) & "-" & digitsOnly.Substring(4)
        End If
    End Function

    Private Function IsValidVehicleIdentifier() As Boolean
        Dim val As String = TextBox7.Text.Trim()
        Dim vType As String = ComboBox1.Text.Trim()

        If String.IsNullOrEmpty(val) Then
            MsgBox("Plate number / MV file number is required.", MsgBoxStyle.Critical)
            Return False
        End If

        If String.Equals(vType, "2 wheels", StringComparison.OrdinalIgnoreCase) Then
            If currentIdMode = VehicleIdMode.TwoWheelMvFile Then
                If Not Regex.IsMatch(val, "^\d{4}-\d{7}$") Then
                    MsgBox("MV File Number must follow the format 0000-0000000 (11 digits).", MsgBoxStyle.Critical)
                    Return False
                End If
            Else
                If val.Length <> 6 OrElse Not Regex.IsMatch(val, "^[A-Z]{3}\d{3}$") Then
                    MsgBox("Plate Number for 2 wheels must be 6 characters: 3 letters followed by 3 numbers (e.g., AAA111).", MsgBoxStyle.Critical)
                    Return False
                End If
            End If
        ElseIf String.Equals(vType, "4 wheels", StringComparison.OrdinalIgnoreCase) Then
            Select Case currentIdMode
                Case VehicleIdMode.TwoWheelMvFile
                    If Not Regex.IsMatch(val, "^\d{4}-\d{7}$") Then
                        MsgBox("MV File Number must follow the format 0000-0000000 (11 digits).", MsgBoxStyle.Critical)
                        Return False
                    End If
                Case VehicleIdMode.TemporaryPlate
                    If val.Length <> 6 OrElse Not Regex.IsMatch(val, "^[A-Z]{2}\d{4}$") Then
                        MsgBox("Temporary Plate must be 6 characters: 2 letters followed by 4 numbers (e.g., AA1111).", MsgBoxStyle.Critical)
                        Return False
                    End If
                Case Else
                    If val.Length <> 7 OrElse Not Regex.IsMatch(val, "^[A-Z]{3}\d{4}$") Then
                        MsgBox("Plate Number for 4 wheels must be 7 characters: 3 letters followed by 4 numbers (e.g., AAA1111).", MsgBoxStyle.Critical)
                        Return False
                    End If
            End Select
        End If

        Return True
    End Function

    Sub SetVehicleControlsEnabled(enabled As Boolean)
        Panel2.Enabled = enabled
        DataGridView1.Enabled = enabled

        ' Keep Rec Number (TextBox6) always disabled and read-only
        TextBox6.ReadOnly = True
        TextBox6.Enabled = False
        TextBox6.TabStop = False

        TextBox7.Enabled = enabled
        TextBox8.Enabled = enabled
        TextBox9.Enabled = enabled
        ComboBox1.Enabled = enabled
        ComboBox2.Enabled = enabled
    End Sub

    Sub disablevehiclesection()
        SetVehicleControlsEnabled(False)
    End Sub

    Sub enablevehiclesection()
        SetVehicleControlsEnabled(True)
    End Sub

    Sub ResetAllControlsToDefault()
        isLoadingVehicle = True
        isFormatting = True
        Try
            TextBox1.Clear()
            TextBox2.Clear()
            TextBox3.Clear()
            TextBox4.Clear()
            TextBox6.Clear()
            TextBox7.Clear()
            TextBox8.Clear()
            TextBox9.Clear()
            TextBox10.Text = "09"

            TextBox2.Enabled = True
            TextBox3.Enabled = True
            TextBox4.Enabled = True
            cb_ext.Enabled = True
            TextBox10.Enabled = True

            load_extensions()
            If cb_ext.Items.Count > 0 Then
                cb_ext.SelectedIndex = 0
            End If

            ComboBox1.SelectedIndex = -1
            ComboBox1.Text = String.Empty
            ComboBox2.Items.Clear()
            ComboBox2.SelectedIndex = -1
            ComboBox2.Text = String.Empty

            currentIdMode = VehicleIdMode.DefaultPlate
            PictureBox1.Image = Nothing
            DataGridView1.Rows.Clear()

            add_vhcl_registerbutton()
            disablevehiclesection()
        Finally
            isFormatting = False
            isLoadingVehicle = False
        End Try
    End Sub

    Private Sub CenterWithinPanel1()
        Me.StartPosition = FormStartPosition.Manual
        Dim targetRect As Rectangle = ResolveBackdropBounds()
        Dim x As Integer = targetRect.Left + (targetRect.Width - Me.Width) \ 2
        Dim y As Integer = targetRect.Top + (targetRect.Height - Me.Height) \ 2
        Me.Location = New Point(x, y)
    End Sub

    Private Sub Customer_add_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        ConfigureTextBoxLimits()
        load_extensions()
        EnsureContactPrefix()
        'AutoNumber()
        RecordNumber()
        'generateqrcode()
        'addregisterbutton()
        add_vhcl_registerbutton()
        readvehicle()
        CenterWithinPanel1()
        ShowBlurBackdrop()

        ' Keep vehicle section disabled only when registering a new customer
        If Panel1.Controls.ContainsKey("btn_Update") Then
            enablevehiclesection()
        Else
            disablevehiclesection()
        End If
    End Sub

    Private Sub Customer_add_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        CenterWithinPanel1()
        SyncBackdropZOrder()
    End Sub

    Private Sub Customer_add_Activated(sender As Object, e As EventArgs) Handles Me.Activated
        SyncBackdropZOrder()
    End Sub

    Private Sub Customer_add_VisibleChanged(sender As Object, e As EventArgs) Handles Me.VisibleChanged
        If Me.Visible AndAlso Not Me.IsDisposed Then
            CenterWithinPanel1()
            ShowBlurBackdrop()
        ElseIf Not Me.Visible AndAlso blurOverlay IsNot Nothing AndAlso Not blurOverlay.IsDisposed Then
            blurOverlay.Hide()
        End If
    End Sub

    Private Sub Customer_add_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        CloseBlurBackdrop()
    End Sub

    Sub generateqrcode()
        Dim qrgen As New QRCodeGenerator
        Dim data = qrgen.CreateQrCode(TextBox1.Text, QRCodeGenerator.ECCLevel.Q)
        Dim code As New QRCode(data)
        PictureBox1.Image = code.GetGraphic(14)
    End Sub

    Sub CreateNewAutoNumber()
        Try
            Dim cmd As New SqlCommand
            With cmd
                .Connection = sqlconn
                .CommandText = "SP_AutoNumber"
                .CommandType = CommandType.StoredProcedure
                .Parameters.AddWithValue("@pfx", "CID")
            End With
            cmd.ExecuteScalar()
            cmd.Dispose()
        Catch ex As Exception
            MsgBox(ex.Message)
        End Try
    End Sub

    Sub AutoNumber()
        Try
            str = "SELECT MAX(NewNumber) FROM Autonumber WHERE pfx = @pfx"
            Using cmd As New SqlCommand(str, sqlconn)
                cmd.Parameters.AddWithValue("@pfx", "CID")
                Dim result As Object = cmd.ExecuteScalar()

                If result Is Nothing OrElse IsDBNull(result) Then
                    CreateNewAutoNumber()

                    Using cmd2 As New SqlCommand(str, sqlconn)
                        cmd2.Parameters.AddWithValue("@pfx", "CID")
                        TextBox1.Text = Convert.ToString(cmd2.ExecuteScalar())
                    End Using
                Else
                    TextBox1.Text = Convert.ToString(result)
                End If
            End Using
        Catch ex As Exception
            MsgBox(ex.Message, MsgBoxStyle.Critical)
        End Try
    End Sub

    Sub CreateNewRecordNumber()
        Try
            Dim cmd As New SqlCommand
            With cmd
                .Connection = sqlconn
                .CommandText = "SP_AutoNumber"
                .CommandType = CommandType.StoredProcedure
                .Parameters.AddWithValue("@pfx", "VHC")
            End With
            cmd.ExecuteScalar()
            cmd.Dispose()
        Catch ex As Exception
            MsgBox(ex.Message)
        End Try
    End Sub

    Sub cleartext()
        TextBox2.Clear()
        TextBox3.Clear()
        TextBox4.Clear()
        If cb_ext.Items.Count > 0 Then
            cb_ext.SelectedIndex = 0
        End If
        isFormatting = True
        Try
            TextBox10.Text = "09"
        Finally
            isFormatting = False
        End Try
    End Sub

    Sub RecordNumber()
        Dim number As String
        str = "SELECT Max(NewNumber) FROM Autonumber where pfx = @pfx"
        cmd = New SqlClient.SqlCommand(str, sqlconn)
        With cmd
            .Parameters.AddWithValue("@pfx", "VHC")
            If IsDBNull(cmd.ExecuteScalar) Then
                CreateNewRecordNumber()
                Dim number1 As String
                str = "SELECT Max(NewNumber) FROM Autonumber where pfx = @pfx"
                cmd = New SqlClient.SqlCommand(str, sqlconn)
                With cmd
                    .Parameters.AddWithValue("@pfx  ", "VHC")
                    number1 = Convert.ToString(cmd.ExecuteScalar)
                    TextBox6.Text = number1
                End With
                cmd.ExecuteNonQuery()
                cmd.Dispose()
            Else
                number = Convert.ToString(cmd.ExecuteScalar)
                TextBox6.Text = number
            End If
        End With
        cmd.ExecuteNonQuery()
        cmd.Dispose()
    End Sub

    Sub addregisterbutton()
        Panel1.Controls.Clear()
        disablevehiclesection()

        Dim btnRgstr As New Button()
        btnRgstr.Text = "Register"
        btnRgstr.Name = "btn_reg"
        btnRgstr.Size = New Size(217, 26)
        btnRgstr.Location = New Point(169, 10)
        btnRgstr.BackColor = Color.RoyalBlue
        btnRgstr.ForeColor = Color.White
        btnRgstr.FlatStyle = FlatStyle.Flat

        AddHandler btnRgstr.Click, AddressOf Btnregister_Click
        Panel1.Controls.Add(btnRgstr)
    End Sub

    Sub addupdatebutton()
        Panel1.Controls.Clear()
        enablevehiclesection()

        Dim btnupdate As New Button()
        btnupdate.Text = "Update"
        btnupdate.Name = "btn_Update"
        btnupdate.Size = New Size(217, 26)
        btnupdate.Location = New Point(169, 10)
        btnupdate.BackColor = Color.DarkGreen
        btnupdate.ForeColor = Color.White
        btnupdate.FlatStyle = FlatStyle.Flat

        AddHandler btnupdate.Click, AddressOf btnupdate_Click
        Panel1.Controls.Add(btnupdate)
    End Sub

    Sub add_vhcl_registerbutton()
        Panel2.Controls.Clear()

        Dim btnvhclrgstr As New Button()
        btnvhclrgstr.Text = "Register Vehicle"
        btnvhclrgstr.Name = "btn_vhclreg"
        btnvhclrgstr.Size = New Size(217, 26)
        btnvhclrgstr.Location = New Point(169, 10)
        btnvhclrgstr.BackColor = Color.RoyalBlue
        btnvhclrgstr.ForeColor = Color.White
        btnvhclrgstr.FlatStyle = FlatStyle.Flat

        AddHandler btnvhclrgstr.Click, AddressOf savevehicle_Click
        Panel2.Controls.Add(btnvhclrgstr)
    End Sub

    Sub vhcl_updatebutton()
        Panel2.Controls.Clear()

        Dim btnvhclupdt As New Button()
        btnvhclupdt.Text = "Update Vehicle"
        btnvhclupdt.Name = "btn_vhclupdt"
        btnvhclupdt.Size = New Size(217, 26)
        btnvhclupdt.Location = New Point(169, 10)
        btnvhclupdt.BackColor = Color.DarkGreen
        btnvhclupdt.ForeColor = Color.White
        btnvhclupdt.FlatStyle = FlatStyle.Flat

        AddHandler btnvhclupdt.Click, AddressOf updatevehicle_Click
        Panel2.Controls.Add(btnvhclupdt)
    End Sub

    Sub savecustomer()
        Dim ms As New MemoryStream
        Dim qr As New IO.MemoryStream
        PictureBox1.Image.Save(qr, System.Drawing.Imaging.ImageFormat.Png)
        query = "Insert into Customer_tbl (CID,Fname,Mname,Lname,Extension,ContactNumber,QRcode,User_stamp,Date_stamp) values
                 (@CID,@Fname,@Mname,@Lname,@Extension,@ContactNumber,@QRcode,@User_stamp,@Date_stamp)"
        cmd = New SqlCommand(query, sqlconn)
        With cmd.Parameters
            .AddWithValue("@CID", TextBox1.Text)
            .AddWithValue("@Fname", TextBox2.Text)
            .AddWithValue("@Mname", TextBox3.Text)
            .AddWithValue("@Lname", TextBox4.Text)
            .AddWithValue("@Extension", cb_ext.Text.Trim())
            .AddWithValue("@ContactNumber", TextBox10.Text)
            .AddWithValue("@QRcode", qr.ToArray())
            .AddWithValue("@User_stamp", Fname.ToString)
            .AddWithValue("@Date_stamp", Date.Now)
        End With
        cmd.ExecuteNonQuery()
    End Sub

    Private Sub Btnregister_Click(sender As Object, e As EventArgs)
        If Not IsValidCustomerDetails() Then
            Exit Sub
        End If

        Dim cid As String = TextBox1.Text.Trim()
        Dim fname As String = TextBox2.Text.Trim()
        Dim mname As String = TextBox3.Text.Trim()
        Dim lname As String = TextBox4.Text.Trim()
        Dim ext As String = If(cb_ext IsNot Nothing, cb_ext.Text.Trim(), String.Empty)
        Dim contact As String = TextBox10.Text.Trim()

        Dim existingId As Boolean = False
        Dim exactDuplicateCid As String = String.Empty
        Dim sameNameMatches As New List(Of String)()

        Using checkCmd As New SqlCommand(
            "SELECT CID, Fname, Mname, Lname, Extension, ContactNumber FROM Customer_tbl",
            sqlconn)
            Using rdr As SqlDataReader = checkCmd.ExecuteReader()
                While rdr.Read()
                    Dim rowCid As String = rdr("CID").ToString().Trim()
                    Dim rowFname As String = rdr("Fname").ToString().Trim()
                    Dim rowMname As String = rdr("Mname").ToString().Trim()
                    Dim rowLname As String = rdr("Lname").ToString().Trim()
                    Dim rowExt As String = rdr("Extension").ToString().Trim()
                    Dim rowContact As String = rdr("ContactNumber").ToString().Trim()

                    If String.Equals(rowCid, cid, StringComparison.OrdinalIgnoreCase) Then
                        existingId = True
                        Exit While
                    End If

                    Dim sameFullName As Boolean =
                        String.Equals(rowFname, fname, StringComparison.OrdinalIgnoreCase) AndAlso
                        String.Equals(rowMname, mname, StringComparison.OrdinalIgnoreCase) AndAlso
                        String.Equals(rowLname, lname, StringComparison.OrdinalIgnoreCase) AndAlso
                        String.Equals(rowExt, ext, StringComparison.OrdinalIgnoreCase)

                    If sameFullName Then
                        If String.Equals(rowContact, contact, StringComparison.OrdinalIgnoreCase) Then
                            exactDuplicateCid = rowCid
                            Exit While
                        End If
                        sameNameMatches.Add($"{rowCid} ({rowContact})")
                    End If
                End While
            End Using
        End Using

        If existingId Then
            MsgBox("CID already exist", MsgBoxStyle.Critical)
            Exit Sub
        End If

        If Not String.IsNullOrEmpty(exactDuplicateCid) Then
            MsgBox($"A customer with the same name and contact number already exists (CID: {exactDuplicateCid}).",
                   MsgBoxStyle.Critical, "Duplicate Customer")
            Exit Sub
        End If

        If sameNameMatches.Count > 0 Then
            Dim fullName As String = String.Join(" ", {fname, mname, lname, ext}.Where(Function(s) Not String.IsNullOrWhiteSpace(s)))
            Dim matchList As String = String.Join(Environment.NewLine & " - ", sameNameMatches)
            Dim promptMsg As String =
                $"A customer named '{fullName}' already exists:" & Environment.NewLine &
                $" - {matchList}" & Environment.NewLine & Environment.NewLine &
                "Are you sure you want to register this as a new customer?"

            If MsgBox(promptMsg, MsgBoxStyle.YesNo + MsgBoxStyle.Question + MsgBoxStyle.DefaultButton2,
                      "Identical Name Warning") <> MsgBoxResult.Yes Then
                Exit Sub
            End If
        End If

        savecustomer()
        Customer_Manager.readcustomer()
        saveindirectory()
        CreateNewAutoNumber()
        disabletextbox()
        enablevehiclesection()
        MsgBox("Customer Registered Successfull", MsgBoxStyle.Information)
    End Sub

    Sub updatecustomer()
        str = "Update Customer_tbl set Fname = @Fname, Mname = @Mname, Lname = @Lname, Extension = @Extension, ContactNumber = @ContactNumber where CID = @CID"
        cmd = New SqlCommand(str, sqlconn)
        With cmd.Parameters
            .AddWithValue("@Fname", TextBox2.Text)
            .AddWithValue("@Mname", TextBox3.Text)
            .AddWithValue("@Lname", TextBox4.Text)
            .AddWithValue("@Extension", cb_ext.Text.Trim())
            .AddWithValue("@ContactNumber", TextBox10.Text)
            .AddWithValue("@CID", TextBox1.Text)
        End With
        cmd.ExecuteNonQuery()
        cmd.Dispose()
    End Sub

    Private Sub updatevehicle_Click(sender As Object, e As EventArgs)
        If Not IsValidVehicleDetails() Then
            Exit Sub
        Else
            vehicle_update()
            Customer_Manager.readcustomer()
            RecordNumber()
            clearvehicletextbox()
            MsgBox("Vehicle Updated Successfull", MsgBoxStyle.Information)
            readvehicle()
            cleartextbox2()
        End If
    End Sub

    Sub cleartextbox2()
        TextBox7.Clear()
        ComboBox1.Text = Nothing
        ComboBox2.Text = Nothing
        TextBox8.Clear()
        TextBox9.Clear()
    End Sub

    Sub vehicle_update()
        query = "Update vehicle_reg set plateNumber = @plateNumber, v_type = @v_type, v_size = @v_size, v_model = @v_model,
                v_color = @v_color where rec = @rec"
        cmd = New SqlCommand(query, sqlconn)
        With cmd.Parameters
            .AddWithValue("@rec", TextBox6.Text)
            .AddWithValue("@plateNumber", TextBox7.Text)
            .AddWithValue("@v_type", ComboBox1.Text)
            .AddWithValue("@v_size", ComboBox2.Text)
            .AddWithValue("@v_model", TextBox8.Text)
            .AddWithValue("@v_color", TextBox9.Text)
        End With
        cmd.ExecuteNonQuery()
        cmd.Dispose()
    End Sub

    Private Sub savevehicle_Click(sender As Object, e As EventArgs)
        Dim existingplate As Boolean = False
        Dim exisitingrecord As Boolean = False
        str = "Select * from vehicle_reg"
        cmd = New SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader
        While dr.Read
            If dr("plateNumber").ToString.Equals(TextBox7.Text) Then
                existingplate = True
            ElseIf dr("rec").ToString.Equals(TextBox6.Text) Then
                exisitingrecord = True
            End If
        End While
        dr.Close()
        cmd.Dispose()

        If existingplate = True Then
            MsgBox("Plate number already exist", MsgBoxStyle.Critical)
        ElseIf exisitingrecord = True Then
            MsgBox("Record number already exist", MsgBoxStyle.Critical)
        ElseIf Not IsValidVehicleDetails() Then
            Exit Sub
        Else
            registervehicle()
            Customer_Manager.readcustomer()
            CreateNewRecordNumber()
            clearvehicletextbox()
            MsgBox("Vehicle Registered Successfull", MsgBoxStyle.Information)
            readvehicle()
        End If
    End Sub

    Sub clearvehicletextbox()
        TextBox6.Clear()
        TextBox7.Clear()
        TextBox8.Clear()
        TextBox9.Clear()
    End Sub

    Private Sub btnupdate_Click(sender As Object, e As EventArgs)
        If Not IsValidCustomerDetails() Then
            Exit Sub
        End If

        Dim fname As String = TextBox2.Text.Trim()
        Dim mname As String = TextBox3.Text.Trim()
        Dim lname As String = TextBox4.Text.Trim()
        Dim ext As String = If(cb_ext IsNot Nothing, cb_ext.Text.Trim(), String.Empty)
        Dim contact As String = TextBox10.Text.Trim()
        Dim cid As String = TextBox1.Text.Trim()

        Dim exactMatchCid As String = String.Empty
        Dim sameNameMatches As New List(Of String)()

        Using checkCmd As New SqlCommand(
            "SELECT CID, ContactNumber FROM Customer_tbl " &
            "WHERE CID <> @CID AND Fname = @Fname AND Mname = @Mname AND Lname = @Lname AND Extension = @Extension",
            sqlconn)
            checkCmd.Parameters.AddWithValue("@CID", cid)
            checkCmd.Parameters.AddWithValue("@Fname", fname)
            checkCmd.Parameters.AddWithValue("@Mname", mname)
            checkCmd.Parameters.AddWithValue("@Lname", lname)
            checkCmd.Parameters.AddWithValue("@Extension", ext)

            Using rdr As SqlDataReader = checkCmd.ExecuteReader()
                While rdr.Read()
                    Dim otherCid As String = rdr("CID").ToString()
                    Dim otherContact As String = rdr("ContactNumber").ToString()

                    If String.Equals(otherContact, contact, StringComparison.OrdinalIgnoreCase) Then
                        exactMatchCid = otherCid
                        Exit While
                    End If

                    sameNameMatches.Add($"{otherCid} ({otherContact})")
                End While
            End Using
        End Using

        If Not String.IsNullOrEmpty(exactMatchCid) Then
            MsgBox($"Another customer with the same name and contact number already exists (CID: {exactMatchCid}).",
                   MsgBoxStyle.Critical, "Duplicate Customer")
            Exit Sub
        End If

        If sameNameMatches.Count > 0 Then
            Dim fullName As String = String.Join(" ", {fname, mname, lname, ext}.Where(Function(s) Not String.IsNullOrWhiteSpace(s)))
            Dim matchList As String = String.Join(Environment.NewLine & " - ", sameNameMatches)
            Dim promptMsg As String =
                $"A customer named '{fullName}' already exists:" & Environment.NewLine &
                $" - {matchList}" & Environment.NewLine & Environment.NewLine &
                "Continue updating this record with the same name?"

            If MsgBox(promptMsg, MsgBoxStyle.YesNo + MsgBoxStyle.Question + MsgBoxStyle.DefaultButton2,
                      "Identical Name Warning") <> MsgBoxResult.Yes Then
                Exit Sub
            End If
        End If

        updatecustomer()
        disabletextbox()
        enablevehiclesection()
        Customer_Manager.readcustomer()
        MsgBox("Customer Updated Successfull", MsgBoxStyle.Information)
    End Sub

    Sub disabletextbox()
        TextBox2.Enabled = False
        TextBox3.Enabled = False
        TextBox4.Enabled = False
        cb_ext.Enabled = False
        TextBox10.Enabled = False
    End Sub

    Sub cleartextbox()
        TextBox2.Clear()
        TextBox3.Clear()
        TextBox4.Clear()
        If cb_ext.Items.Count > 0 Then
            cb_ext.SelectedIndex = 0
        End If
        isFormatting = True
        Try
            TextBox10.Text = "09"
        Finally
            isFormatting = False
        End Try
    End Sub

    Sub saveindirectory()
        Dim customerID As String = TextBox1.Text.Trim()
        If String.IsNullOrEmpty(customerID) Then
            MessageBox.Show("Please enter a Customer ID before saving the QR code.")
            Exit Sub
        End If

        If PictureBox1.Image Is Nothing Then
            MessageBox.Show("No QR code image is loaded.")
            Exit Sub
        End If

        For Each badChar As Char In IO.Path.GetInvalidFileNameChars()
            customerID = customerID.Replace(badChar, "_"c)
        Next

        Dim folder As String = Path.Combine(Application.StartupPath, "QR Code")
        If Not Directory.Exists(folder) Then
            Directory.CreateDirectory(folder)
        End If

        Dim filePath As String = Path.Combine(folder, customerID & ".png")

        Using bmp As New Bitmap(PictureBox1.Image)
            bmp.Save(filePath, ImageFormat.Png)
        End Using

        MessageBox.Show("QR code saved to:" & vbCrLf & filePath)
    End Sub

    Sub registervehicle()
        query = "Insert into vehicle_reg (rec,CID,plateNumber,v_type,v_size,v_model,v_color,user_stamp,date_stamp) values
                (@rec,@CID,@plateNumber,@v_type,@v_size,@v_model,@v_color,@user_stamp,@date_stamp)"
        cmd = New SqlCommand(query, sqlconn)
        With cmd.Parameters
            .AddWithValue("@rec", TextBox6.Text)
            .AddWithValue("@CID", TextBox1.Text)
            .AddWithValue("@plateNumber", TextBox7.Text)
            .AddWithValue("@v_type", ComboBox1.Text)
            .AddWithValue("@v_size", ComboBox2.Text)
            .AddWithValue("@v_model", TextBox8.Text)
            .AddWithValue("@v_color", TextBox9.Text)
            .AddWithValue("@user_stamp", Fname.ToString)
            .AddWithValue("@date_stamp", Date.Now)
        End With
        cmd.ExecuteNonQuery()
        cmd.Dispose()
    End Sub

    Private Sub ComboBox1_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ComboBox1.SelectedIndexChanged
        With ComboBox2
            .Items.Clear()

            If ComboBox1.SelectedIndex = 0 Then
                .Items.Add("Small")
                .Items.Add("Large")
            ElseIf ComboBox1.SelectedIndex = 1 Then
                .Items.Add("Small")
                .Items.Add("Medium")
                .Items.Add("Large")
                .Items.Add("Extra Large")
            End If
        End With

        If isLoadingVehicle Then Exit Sub

        Dim vType As String = ComboBox1.Text.Trim()
        If String.Equals(vType, "2 wheels", StringComparison.OrdinalIgnoreCase) Then
            Dim defaultTwoWheel As VehicleIdMode = If(currentIdMode = VehicleIdMode.TwoWheelMvFile,
                                                      VehicleIdMode.TwoWheelMvFile,
                                                      VehicleIdMode.TwoWheelPlate)
            currentIdMode = PromptVehicleIdMode(vType, defaultTwoWheel)
            isFormatting = True
            TextBox7.Clear()
            isFormatting = False
        ElseIf String.Equals(vType, "4 wheels", StringComparison.OrdinalIgnoreCase) Then
            Dim defaultFourWheel As VehicleIdMode = If(currentIdMode = VehicleIdMode.TwoWheelMvFile OrElse currentIdMode = VehicleIdMode.TemporaryPlate,
                                                       currentIdMode,
                                                       VehicleIdMode.FourWheelPlate)
            currentIdMode = PromptVehicleIdMode(vType, defaultFourWheel)
            isFormatting = True
            TextBox7.Clear()
            isFormatting = False
        Else
            currentIdMode = VehicleIdMode.DefaultPlate
        End If
    End Sub

    Sub readvehicle()
        DataGridView1.Rows.Clear()
        str = "Select * from vehicle_reg where CID = @CID"
        cmd = New SqlCommand(str, sqlconn)
        cmd.Parameters.AddWithValue("@CID", TextBox1.Text)
        dr = cmd.ExecuteReader
        While dr.Read
            DataGridView1.Rows.Add(dr("rec"), dr("plateNumber"), dr("v_type") + " " + dr("v_size") + " " + dr("v_model") + " " +
                                   dr("v_color"), "Edit", "Delete")
        End While
        dr.Close()
        cmd.Dispose()
    End Sub

    Private Sub Panel2_Paint(sender As Object, e As PaintEventArgs) Handles Panel2.Paint

    End Sub

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick
        Dim i As Integer = DataGridView1.CurrentRow.Index

        If e.ColumnIndex = 3 Then
            vhcl_updatebutton()
            TextBox6.Text = DataGridView1.Item(0, i).Value

            str = "Select * from vehicle_reg where rec = '" & TextBox6.Text & "'"
            cmd = New SqlCommand(str, sqlconn)
            dr = cmd.ExecuteReader
            isLoadingVehicle = True
            isFormatting = True
            Try
                While dr.Read
                    TextBox7.Text = dr("plateNumber").ToString
                    ComboBox1.Text = dr("v_type").ToString
                    ComboBox2.Text = dr("v_size").ToString
                    TextBox8.Text = dr("v_model").ToString
                    TextBox9.Text = dr("v_color").ToString

                    Dim existingVal As String = TextBox7.Text.Trim()
                    Dim vType As String = ComboBox1.Text.Trim()

                    If Regex.IsMatch(existingVal, "^\d{4}-\d{7}$") Then
                        currentIdMode = VehicleIdMode.TwoWheelMvFile
                    ElseIf String.Equals(vType, "2 wheels", StringComparison.OrdinalIgnoreCase) Then
                        currentIdMode = VehicleIdMode.TwoWheelPlate
                    ElseIf String.Equals(vType, "4 wheels", StringComparison.OrdinalIgnoreCase) Then
                        If Regex.IsMatch(existingVal, "^[A-Z]{2}\d{4}$", RegexOptions.IgnoreCase) Then
                            currentIdMode = VehicleIdMode.TemporaryPlate
                        Else
                            currentIdMode = VehicleIdMode.FourWheelPlate
                        End If
                    Else
                        currentIdMode = VehicleIdMode.DefaultPlate
                    End If
                End While
            Finally
                isFormatting = False
                isLoadingVehicle = False
                dr.Close()
                cmd.Dispose()
            End Try
        ElseIf e.ColumnIndex = 4 Then
            Dim confirm = MsgBox("Are you sure you want to delete this vehicle?", MsgBoxStyle.YesNo + MsgBoxStyle.Question, "Confirm Delete")
            If confirm = MsgBoxResult.Yes Then
                str = "Delete from vehicle_reg where rec = '" & DataGridView1.Item(0, i).Value & "'"
                cmd = New SqlCommand(str, sqlconn)
                cmd.ExecuteNonQuery()
                cmd.Dispose()
                MsgBox("Vehicle Deleted Successfully", MsgBoxStyle.Information)
                readvehicle()
                Customer_Manager.readcustomer()
            End If
        End If
    End Sub

    Sub load_extensions()
        cb_ext.Items.Clear()
        cb_ext.Items.AddRange(New Object() {
            "",
            "Jr.",
            "Sr.",
            "II",
            "III",
            "IV",
            "V",
            "VI",
            "VII",
            "VIII",
            "IX",
            "X",
            "1st",
            "2nd",
            "3rd"
        })
        cb_ext.SelectedIndex = 0
    End Sub

    Private Sub ComboBox2_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ComboBox2.SelectedIndexChanged

    End Sub

    ' First Name (max 30 chars, capitalized, name characters only)
    Private Sub TextBox2_KeyPress(sender As Object, e As KeyPressEventArgs) Handles TextBox2.KeyPress
        HandleFieldKeyPress(e, "Name")
    End Sub

    Private Sub TextBox2_TextChanged(sender As Object, e As EventArgs) Handles TextBox2.TextChanged
        ApplyCapitalizedFormatting(TextBox2, 30, fieldMode:="Name")
    End Sub

    ' Middle Name (max 25 chars, capitalized, name characters only)
    Private Sub TextBox3_KeyPress(sender As Object, e As KeyPressEventArgs) Handles TextBox3.KeyPress
        HandleFieldKeyPress(e, "Name")
    End Sub

    Private Sub TextBox3_TextChanged(sender As Object, e As EventArgs) Handles TextBox3.TextChanged
        ApplyCapitalizedFormatting(TextBox3, 25, fieldMode:="Name")
    End Sub

    ' Last Name (max 30 chars, capitalized, last-name characters only)
    Private Sub TextBox4_KeyPress(sender As Object, e As KeyPressEventArgs) Handles TextBox4.KeyPress
        HandleFieldKeyPress(e, "LastName")
    End Sub

    Private Sub TextBox4_TextChanged(sender As Object, e As EventArgs) Handles TextBox4.TextChanged
        ApplyCapitalizedFormatting(TextBox4, 30, fieldMode:="LastName")
    End Sub

    ' Contact Number (always starts with 09, max 11 digits only)
    Private Sub TextBox10_Enter(sender As Object, e As EventArgs) Handles TextBox10.Enter
        EnsureContactPrefix()
    End Sub

    Private Sub TextBox10_KeyDown(sender As Object, e As KeyEventArgs) Handles TextBox10.KeyDown
        ' Prevent Backspace or Delete from removing the leading "09"
        If e.KeyCode = Keys.Back AndAlso TextBox10.SelectionStart <= 2 AndAlso TextBox10.SelectionLength = 0 Then
            e.SuppressKeyPress = True
        ElseIf e.KeyCode = Keys.Delete AndAlso TextBox10.SelectionStart < 2 AndAlso TextBox10.SelectionLength = 0 Then
            e.SuppressKeyPress = True
        End If
    End Sub

    Private Sub TextBox10_KeyPress(sender As Object, e As KeyPressEventArgs) Handles TextBox10.KeyPress
        HandleFieldKeyPress(e, "Phone")
    End Sub

    Private Sub TextBox10_TextChanged(sender As Object, e As EventArgs) Handles TextBox10.TextChanged
        If isFormatting Then Return

        isFormatting = True
        Try
            Dim selStart As Integer = TextBox10.SelectionStart
            Dim formatted As String = FormatContactNumber(TextBox10.Text)

            If TextBox10.Text <> formatted Then
                TextBox10.Text = formatted
            End If
            TextBox10.SelectionStart = Math.Max(2, Math.Min(selStart, TextBox10.Text.Length))
        Finally
            isFormatting = False
        End Try
    End Sub

    ' Vehicle Model (max 25 chars, capitalized, model characters only)
    Private Sub TextBox8_KeyPress(sender As Object, e As KeyPressEventArgs) Handles TextBox8.KeyPress
        HandleFieldKeyPress(e, "Model")
    End Sub

    Private Sub TextBox8_TextChanged(sender As Object, e As EventArgs) Handles TextBox8.TextChanged
        ApplyCapitalizedFormatting(TextBox8, 25, fieldMode:="Model")
    End Sub

    ' Vehicle Color (max 15 chars, capitalized, letters and spaces only)
    Private Sub TextBox9_KeyPress(sender As Object, e As KeyPressEventArgs) Handles TextBox9.KeyPress
        HandleFieldKeyPress(e, "Color")
    End Sub

    Private Sub TextBox9_TextChanged(sender As Object, e As EventArgs) Handles TextBox9.TextChanged
        ApplyCapitalizedFormatting(TextBox9, 15, fieldMode:="Color")
    End Sub

    Private Sub TextBox7_TextChanged(sender As Object, e As EventArgs) Handles TextBox7.TextChanged
        If isFormatting Then Return

        isFormatting = True
        Try
            Dim txt As TextBox = DirectCast(sender, TextBox)
            Dim formatted As String

            Select Case currentIdMode
                Case VehicleIdMode.TwoWheelMvFile
                    formatted = FormatMvFileNumber(txt.Text)
                Case VehicleIdMode.TwoWheelPlate
                    formatted = FormatTwoWheelPlate(txt.Text)
                Case VehicleIdMode.FourWheelPlate
                    formatted = FormatFourWheelPlate(txt.Text)
                Case VehicleIdMode.TemporaryPlate
                    formatted = FormatTemporaryPlate(txt.Text)
                Case Else
                    formatted = FormatCodeInput(txt.Text)
            End Select

            If txt.Text <> formatted Then
                txt.Text = formatted
                txt.SelectionStart = txt.Text.Length
            End If
        Finally
            isFormatting = False
        End Try
    End Sub

    Private Sub TextBox1_TextChanged(sender As Object, e As EventArgs) Handles TextBox1.TextChanged

    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        CloseBlurBackdrop()
        ResetAllControlsToDefault()
        Me.Close()
    End Sub

    Private Sub Panel1_Paint(sender As Object, e As PaintEventArgs) Handles Panel1.Paint

    End Sub

    Private Sub ComboBox3_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cb_ext.SelectedIndexChanged

    End Sub
End Class