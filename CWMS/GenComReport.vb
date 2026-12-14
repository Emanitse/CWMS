Imports System.Globalization
Imports System.Text
Imports Microsoft.Reporting.WinForms

Public Class GenComReport
    Private Const MaxExpenseLength As Integer = 12

    Private backdropBox As PictureBox
    Private isUpdatingLayout As Boolean = False
    Private isBackdropCaptured As Boolean = False
    Private isFormattingExpense As Boolean = False

    Private Sub CenterWithinParent()
        If Me.Parent Is Nothing Then Return

        Dim x As Integer = Math.Max(0, (Me.Parent.ClientSize.Width - Me.Width) \ 2)
        Dim y As Integer = Math.Max(0, (Me.Parent.ClientSize.Height - Me.Height) \ 2)
        Me.Location = New Point(x, y)
    End Sub

    Private Function SanitizeExpenseInput(rawText As String) As String
        If String.IsNullOrEmpty(rawText) Then Return String.Empty

        Dim cleaned As New StringBuilder(rawText.Length)
        Dim seenDot As Boolean = False

        For Each ch As Char In rawText
            If Char.IsDigit(ch) Then
                cleaned.Append(ch)
            ElseIf ch = "."c AndAlso Not seenDot Then
                cleaned.Append(ch)
                seenDot = True
            End If
        Next

        Dim raw As String = cleaned.ToString()
        If raw.Length > 1 AndAlso raw.StartsWith("0"c) AndAlso raw(1) <> "."c Then
            raw = raw.TrimStart("0"c)
            If raw = String.Empty Then raw = "0"
        End If

        If raw.Length > MaxExpenseLength Then
            raw = raw.Substring(0, MaxExpenseLength)
        End If

        Return raw
    End Function

    Private Function FormatExpenseWhileTyping(rawText As String) As String
        Dim clean As String = SanitizeExpenseInput(rawText)
        If String.IsNullOrEmpty(clean) Then Return String.Empty

        Dim hasDot As Boolean = clean.Contains("."c)
        Dim parts = clean.Split("."c)
        Dim intDigits As String = parts(0)
        Dim decDigits As String = If(parts.Length > 1, parts(1), String.Empty)

        If decDigits.Length > 2 Then
            decDigits = decDigits.Substring(0, 2)
        End If

        Dim intVal As Decimal
        Dim formattedInt As String
        If Decimal.TryParse(intDigits, NumberStyles.None, CultureInfo.InvariantCulture, intVal) Then
            formattedInt = intVal.ToString("#,##0", CultureInfo.InvariantCulture)
        Else
            formattedInt = intDigits
        End If

        If hasDot Then
            Return formattedInt & "." & decDigits
        End If

        Return formattedInt
    End Function

    Private Function ParseExpense(txt As TextBox) As Decimal
        If txt Is Nothing Then Return 0D

        Dim clean As String = SanitizeExpenseInput(txt.Text)
        If String.IsNullOrEmpty(clean) OrElse clean = "." Then Return 0D

        Dim val As Decimal
        If Decimal.TryParse(
            clean,
            NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            val
        ) AndAlso val >= 0D Then
            Return Math.Round(val, 2, MidpointRounding.AwayFromZero)
        End If

        Return 0D
    End Function

    Private Sub FormatExpenseBoxFinal(tb As TextBox)
        If tb Is Nothing Then Return

        Dim val As Decimal = ParseExpense(tb)
        isFormattingExpense = True
        Try
            tb.Text = val.ToString("#,##0.00", CultureInfo.InvariantCulture)
        Finally
            isFormattingExpense = False
        End Try
    End Sub

    Private Sub EnsureBackgroundBlur()
        If isUpdatingLayout OrElse Me.Parent Is Nothing Then Return
        If Me.Parent.ClientSize.Width <= 0 OrElse Me.Parent.ClientSize.Height <= 0 Then Return

        If backdropBox Is Nothing Then
            backdropBox = New PictureBox With {
                .Name = "ReportBackdropBlur",
                .Location = Point.Empty,
                .SizeMode = PictureBoxSizeMode.StretchImage
            }
            Me.Parent.Controls.Add(backdropBox)
        End If

        backdropBox.Size = Me.Parent.ClientSize

        If Not isBackdropCaptured Then
            isUpdatingLayout = True
            Try
                backdropBox.Visible = False
                Me.Visible = False

                Dim snap As New Bitmap(Me.Parent.ClientSize.Width, Me.Parent.ClientSize.Height)
                Me.Parent.DrawToBitmap(snap, New Rectangle(0, 0, snap.Width, snap.Height))

                Dim smallW As Integer = Math.Max(1, snap.Width \ 6)
                Dim smallH As Integer = Math.Max(1, snap.Height \ 6)
                Dim blurred As New Bitmap(snap.Width, snap.Height)

                Using smallBmp As New Bitmap(smallW, smallH)
                    Using gSmall As Graphics = Graphics.FromImage(smallBmp)
                        gSmall.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBilinear
                        gSmall.DrawImage(snap, 0, 0, smallW, smallH)
                    End Using

                    Using gBlur As Graphics = Graphics.FromImage(blurred)
                        gBlur.InterpolationMode = Drawing2D.InterpolationMode.HighQualityBicubic
                        gBlur.DrawImage(smallBmp, 0, 0, blurred.Width, blurred.Height)

                        Using dimBrush As New SolidBrush(Color.FromArgb(75, 15, 23, 42))
                            gBlur.FillRectangle(dimBrush, 0, 0, blurred.Width, blurred.Height)
                        End Using
                    End Using
                End Using

                snap.Dispose()

                If backdropBox.Image IsNot Nothing Then
                    backdropBox.Image.Dispose()
                End If
                backdropBox.Image = blurred
                isBackdropCaptured = True
            Finally
                Me.Visible = True
                backdropBox.Visible = True
                backdropBox.BringToFront()
                Me.BringToFront()
                isUpdatingLayout = False
            End Try
        Else
            backdropBox.Visible = True
            backdropBox.BringToFront()
            Me.BringToFront()
        End If
    End Sub

    Private Sub RemoveBackgroundBlur()
        isBackdropCaptured = False
        If backdropBox IsNot Nothing Then
            If Me.Parent IsNot Nothing AndAlso Me.Parent.Controls.Contains(backdropBox) Then
                Me.Parent.Controls.Remove(backdropBox)
            End If
            If backdropBox.Image IsNot Nothing Then
                backdropBox.Image.Dispose()
            End If
            backdropBox.Dispose()
            backdropBox = Nothing
        End If
    End Sub

    Private Sub ParentContainer_Resize(sender As Object, e As EventArgs)
        If isUpdatingLayout Then Return
        CenterWithinParent()
        If backdropBox IsNot Nothing Then
            backdropBox.Size = Me.Parent.ClientSize
        End If
    End Sub

    Private Sub ExpenseTextBox_Enter(sender As Object, e As EventArgs) _
        Handles txtWaterBill.Enter, txtElectricityBill.Enter, txtCleaningMaterials.Enter

        Dim tb = TryCast(sender, TextBox)
        If tb Is Nothing Then Return

        Dim val As Decimal = ParseExpense(tb)
        If val = 0D Then
            tb.Clear()
        Else
            tb.SelectAll()
        End If
    End Sub

    Private Sub ExpenseTextBox_Leave(sender As Object, e As EventArgs) _
        Handles txtWaterBill.Leave, txtElectricityBill.Leave, txtCleaningMaterials.Leave

        Dim tb = TryCast(sender, TextBox)
        If tb Is Nothing Then Return

        FormatExpenseBoxFinal(tb)
    End Sub

    Private Sub ExpenseTextBox_KeyPress(sender As Object, e As KeyPressEventArgs) _
        Handles txtWaterBill.KeyPress, txtElectricityBill.KeyPress, txtCleaningMaterials.KeyPress

        Dim tb = TryCast(sender, TextBox)
        If tb Is Nothing Then Return

        If Char.IsControl(e.KeyChar) Then Return
        If Char.IsDigit(e.KeyChar) Then Return
        If e.KeyChar = "."c AndAlso Not tb.Text.Contains(".") Then Return

        e.Handled = True
    End Sub

    Private Sub ExpenseTextBox_TextChanged(sender As Object, e As EventArgs) _
        Handles txtWaterBill.TextChanged, txtElectricityBill.TextChanged, txtCleaningMaterials.TextChanged

        If isFormattingExpense Then Return
        Dim tb = TryCast(sender, TextBox)
        If tb Is Nothing Then Return

        isFormattingExpense = True
        Try
            Dim oldText As String = tb.Text
            Dim oldSelStart As Integer = Math.Max(0, Math.Min(tb.SelectionStart, oldText.Length))
            Dim digitsAndDotsBeforeCaret As Integer = SanitizeExpenseInput(oldText.Substring(0, oldSelStart)).Length

            Dim formatted As String = FormatExpenseWhileTyping(oldText)
            If Not String.Equals(oldText, formatted, StringComparison.Ordinal) Then
                tb.Text = formatted

                Dim newPos As Integer = 0
                Dim matchedChars As Integer = 0
                While newPos < formatted.Length AndAlso matchedChars < digitsAndDotsBeforeCaret
                    Dim c As Char = formatted(newPos)
                    If Char.IsDigit(c) OrElse c = "."c Then
                        matchedChars += 1
                    End If
                    newPos += 1
                End While
                tb.SelectionStart = Math.Max(0, Math.Min(newPos, formatted.Length))
            End If
        Finally
            isFormattingExpense = False
        End Try
    End Sub

    Private Sub ConfigureExpenseInputs()
        Dim expenseBoxes As TextBox() = {
            txtWaterBill,
            txtElectricityBill,
            txtCleaningMaterials
        }

        For Each tb In expenseBoxes
            If tb IsNot Nothing Then
                tb.MaxLength = MaxExpenseLength
                FormatExpenseBoxFinal(tb)
            End If
        Next
    End Sub

    Private Sub GenComReport_ParentChanged(sender As Object, e As EventArgs) Handles Me.ParentChanged
        If isUpdatingLayout Then Return
        CenterWithinParent()
        If Me.Parent IsNot Nothing Then
            AddHandler Me.Parent.Resize, AddressOf ParentContainer_Resize
            EnsureBackgroundBlur()
        End If
    End Sub

    Private Sub GenComReport_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.DoubleBuffered = True
        ConfigureExpenseInputs()
        CenterWithinParent()
        EnsureBackgroundBlur()
    End Sub

    Private Sub GenComReport_VisibleChanged(sender As Object, e As EventArgs) Handles Me.VisibleChanged
        If isUpdatingLayout Then Return
        If Me.Visible AndAlso Me.Parent IsNot Nothing Then
            CenterWithinParent()
            EnsureBackgroundBlur()
        ElseIf Not Me.Visible AndAlso backdropBox IsNot Nothing Then
            backdropBox.Visible = False
        End If
    End Sub

    Private Sub GenComReport_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        RemoveBackgroundBlur()

        If Application.OpenForms().OfType(Of Dashboard)().Any() Then
            Dashboard.Time.Show()
            Dashboard.Dts.Show()
            Dashboard.loadslots()
        End If
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        Me.Transaction_tblTableAdapter.Fill(
            Me.DataSet1.Transaction_tbl,
            DateTimePicker1.Value.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture),
            DateTimePicker2.Value.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture)
        )

        FormatExpenseBoxFinal(txtWaterBill)
        FormatExpenseBoxFinal(txtElectricityBill)
        FormatExpenseBoxFinal(txtCleaningMaterials)

        Dim waterBill As Decimal = ParseExpense(txtWaterBill)
        Dim electricityBill As Decimal = ParseExpense(txtElectricityBill)
        Dim cleaningMaterials As Decimal = ParseExpense(txtCleaningMaterials)

        Dim generatedBy As String = If(Fname IsNot Nothing, Fname.ToString(), String.Empty)

        Dim reportParams As New List(Of ReportParameter) From {
            New ReportParameter("dfrom", DateTimePicker1.Value.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture)),
            New ReportParameter("dto", DateTimePicker2.Value.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture)),
            New ReportParameter("fname", generatedBy),
            New ReportParameter("water_bill", waterBill.ToString("#,##0.00", CultureInfo.InvariantCulture)),
            New ReportParameter("electricity_bill", electricityBill.ToString("#,##0.00", CultureInfo.InvariantCulture)),
            New ReportParameter("cleaning_materials", cleaningMaterials.ToString("#,##0.00", CultureInfo.InvariantCulture))
        }

        ReportViewer1.LocalReport.SetParameters(reportParams)
        Me.ReportViewer1.RefreshReport()
    End Sub
End Class