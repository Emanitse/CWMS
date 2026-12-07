Imports Microsoft.Reporting.WinForms

Public Class CommissionSumRep
    Private WithEvents btnExit As Button
    Private backdropBox As PictureBox
    Private isUpdatingLayout As Boolean = False
    Private isBackdropCaptured As Boolean = False

    Private Sub InitializeExitButton()
        If btnExit IsNot Nothing Then
            PositionTopBarControls()
            Return
        End If

        btnExit = New Button With {
            .Name = "btnExit",
            .Text = "✕",
            .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
            .Size = New Size(28, 24),
            .BackColor = Color.IndianRed,
            .ForeColor = Color.White,
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand,
            .TabStop = False
        }
        btnExit.FlatAppearance.BorderSize = 0

        Me.Controls.Add(btnExit)
        btnExit.BringToFront()
        PositionTopBarControls()
    End Sub

    Private Sub PositionTopBarControls()
        If btnExit Is Nothing Then Return

        Dim marginRight As Integer = 10
        Dim topY As Integer = 6

        btnExit.Location = New Point(Math.Max(10, Me.ClientSize.Width - btnExit.Width - marginRight), topY)

        If Button1 IsNot Nothing Then
            Dim gap As Integer = 8
            Dim maxButtonRight As Integer = btnExit.Left - gap
            If Button1.Right > maxButtonRight Then
                Button1.Left = Math.Max(10, maxButtonRight - Button1.Width)
            End If
            Button1.Top = topY + ((btnExit.Height - Button1.Height) \ 2)
        End If
    End Sub

    Private Sub CenterWithinParent()
        If Me.Parent Is Nothing Then Return

        Dim x As Integer = Math.Max(0, (Me.Parent.ClientSize.Width - Me.Width) \ 2)
        Dim y As Integer = Math.Max(0, (Me.Parent.ClientSize.Height - Me.Height) \ 2)
        Me.Location = New Point(x, y)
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

    Private Sub CommissionSumRep_ParentChanged(sender As Object, e As EventArgs) Handles Me.ParentChanged
        If isUpdatingLayout Then Return
        CenterWithinParent()
        If Me.Parent IsNot Nothing Then
            AddHandler Me.Parent.Resize, AddressOf ParentContainer_Resize
            EnsureBackgroundBlur()
        End If
    End Sub

    Private Sub CommissionSumRep_Resize(sender As Object, e As EventArgs) Handles Me.Resize
        PositionTopBarControls()
    End Sub

    Private Sub CommissionSumRep_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.DoubleBuffered = True
        InitializeExitButton()
        CenterWithinParent()
        EnsureBackgroundBlur()
    End Sub

    Private Sub CommissionSumRep_VisibleChanged(sender As Object, e As EventArgs) Handles Me.VisibleChanged
        If isUpdatingLayout Then Return
        If Me.Visible AndAlso Me.Parent IsNot Nothing Then
            CenterWithinParent()
            EnsureBackgroundBlur()
        ElseIf Not Me.Visible AndAlso backdropBox IsNot Nothing Then
            backdropBox.Visible = False
        End If
    End Sub

    Private Sub CommissionSumRep_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        RemoveBackgroundBlur()
    End Sub

    Private Sub btnExit_Click(sender As Object, e As EventArgs) Handles btnExit.Click
        RemoveBackgroundBlur()

        If Application.OpenForms().OfType(Of Dashboard)().Any() Then
            Dashboard.Time.Show()
            Dashboard.Dts.Show()
            Dashboard.loadslots()
        End If

        Me.Close()
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        ' Replace DataTable2TableAdapter / DataTable2 with your actual TableAdapter & DataTable names in DataSet1
        Dim adapter As New DataSet1TableAdapters.DataTable2TableAdapter()
        Dim dt As New DataSet1.DataTable2DataTable()
        adapter.Fill(dt)

        ' Supply the DataTable to ReportViewer1 (must match the dataset name in your .rdlc)
        ReportViewer1.LocalReport.DataSources.Clear()
        ReportViewer1.LocalReport.DataSources.Add(New ReportDataSource("DataSet1", CType(dt, DataTable)))

        ' Only set report parameters if your .rdlc actually defines them:
        ' Dim params As New List(Of ReportParameter) From {
        '     New ReportParameter("dfrom", DateTimePicker1.Value.ToString("yyyy-MM-dd")),
        '     New ReportParameter("dto", DateTimePicker2.Value.ToString("yyyy-MM-dd"))
        ' }
        ' ReportViewer1.LocalReport.SetParameters(params)

        ReportViewer1.RefreshReport()
    End Sub
End Class