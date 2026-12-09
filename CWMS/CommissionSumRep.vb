Imports System.Data.Sql
Imports System.Data.SqlClient
Imports System.Drawing
Imports System.Linq

Public Class CommissionSumRep
    Private backdropBox As PictureBox
    Private blurHostContainer As Control
    Private isUpdatingLayout As Boolean = False
    Private isBackdropCaptured As Boolean = False

    Private Function ResolveTargetPanel1() As Control
        If Me.Parent IsNot Nothing AndAlso Not Me.Parent.IsDisposed Then
            Return Me.Parent
        End If

        Dim dashForm As Dashboard = Application.OpenForms().OfType(Of Dashboard)().FirstOrDefault(
            Function(d) d IsNot Nothing AndAlso Not d.IsDisposed AndAlso d.Visible AndAlso d.IsHandleCreated
        )
        If dashForm IsNot Nothing Then
            Dim foundInDash As Control = dashForm.Controls.Find("Panel1", True).FirstOrDefault()
            If foundInDash IsNot Nothing AndAlso Not foundInDash.IsDisposed AndAlso foundInDash.IsHandleCreated Then
                Return foundInDash
            End If
            Return dashForm
        End If

        If Me.Owner IsNot Nothing AndAlso Not Me.Owner.IsDisposed AndAlso Me.Owner.IsHandleCreated Then
            Dim foundInOwner As Control = Me.Owner.Controls.Find("Panel1", True).FirstOrDefault()
            If foundInOwner IsNot Nothing AndAlso Not foundInOwner.IsDisposed AndAlso foundInOwner.IsHandleCreated Then
                Return foundInOwner
            End If
            Return Me.Owner
        End If

        Return Nothing
    End Function

    Private Function ResolveBlurHost() As Control
        If Me.Parent IsNot Nothing AndAlso Not Me.Parent.IsDisposed Then
            Return Me.Parent
        End If

        Dim p1 As Control = ResolveTargetPanel1()
        If p1 IsNot Nothing AndAlso Not p1.IsDisposed AndAlso p1.IsHandleCreated AndAlso
           p1.ClientSize.Width > 0 AndAlso p1.ClientSize.Height > 0 Then
            Return p1
        End If

        Return Nothing
    End Function

    Private Sub AttachBlurHostResize(ByVal host As Control)
        If blurHostContainer Is host Then Return
        DetachBlurHostResize()
        blurHostContainer = host
        If blurHostContainer IsNot Nothing Then
            AddHandler blurHostContainer.Resize, AddressOf BlurHostContainer_Resize
        End If
    End Sub

    Private Sub DetachBlurHostResize()
        If blurHostContainer IsNot Nothing Then
            RemoveHandler blurHostContainer.Resize, AddressOf BlurHostContainer_Resize
            blurHostContainer = Nothing
        End If
    End Sub

    Private Sub BlurHostContainer_Resize(sender As Object, e As EventArgs)
        If isUpdatingLayout Then Return
        CenterWithinPanel1()
        If backdropBox IsNot Nothing AndAlso blurHostContainer IsNot Nothing AndAlso Not blurHostContainer.IsDisposed Then
            backdropBox.Size = blurHostContainer.ClientSize
        End If
    End Sub

    Private Sub EnsureBackgroundBlur()
        If isUpdatingLayout OrElse Me.IsDisposed Then Return

        Dim host As Control = ResolveBlurHost()
        If host Is Nothing OrElse host.ClientSize.Width <= 0 OrElse host.ClientSize.Height <= 0 Then
            If backdropBox IsNot Nothing Then
                backdropBox.Visible = False
            End If
            Return
        End If

        If backdropBox IsNot Nothing AndAlso backdropBox.Parent IsNot host Then
            RemoveBackgroundBlur()
        End If

        AttachBlurHostResize(host)

        If backdropBox Is Nothing Then
            backdropBox = New PictureBox With {
                .Name = "CommissionSumRepBackdropBlur",
                .Location = Point.Empty,
                .SizeMode = PictureBoxSizeMode.StretchImage
            }
            host.Controls.Add(backdropBox)
        End If

        backdropBox.Size = host.ClientSize

        If Not isBackdropCaptured Then
            Dim isChildOfHost As Boolean = (Me.Parent Is host)
            isUpdatingLayout = True
            Try
                backdropBox.Visible = False
                If isChildOfHost Then
                    Me.Visible = False
                End If

                Dim snap As New Bitmap(host.ClientSize.Width, host.ClientSize.Height)
                host.DrawToBitmap(snap, New Rectangle(0, 0, snap.Width, snap.Height))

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
                If isChildOfHost Then
                    Me.Visible = True
                End If
                backdropBox.Visible = True
                backdropBox.BringToFront()
                If isChildOfHost Then
                    Me.BringToFront()
                End If
                isUpdatingLayout = False
            End Try
        Else
            backdropBox.Visible = True
            backdropBox.BringToFront()
            If Me.Parent Is host Then
                Me.BringToFront()
            End If
        End If
    End Sub

    Private Sub RemoveBackgroundBlur()
        isBackdropCaptured = False
        DetachBlurHostResize()
        If backdropBox IsNot Nothing Then
            If backdropBox.Parent IsNot Nothing AndAlso backdropBox.Parent.Controls.Contains(backdropBox) Then
                backdropBox.Parent.Controls.Remove(backdropBox)
            End If
            If backdropBox.Image IsNot Nothing Then
                backdropBox.Image.Dispose()
            End If
            backdropBox.Dispose()
            backdropBox = Nothing
        End If
    End Sub

    Private Sub CenterWithinPanel1()
        If Me.IsDisposed OrElse Me.WindowState = FormWindowState.Maximized Then Return

        If Me.Parent IsNot Nothing Then
            Me.Location = New Point(
                Math.Max(0, (Me.Parent.ClientSize.Width - Me.Width) \ 2),
                Math.Max(0, (Me.Parent.ClientSize.Height - Me.Height) \ 2)
            )
            Return
        End If

        Me.StartPosition = FormStartPosition.Manual
        Dim p1 As Control = ResolveTargetPanel1()

        If p1 IsNot Nothing AndAlso p1.Visible AndAlso p1.Width > 0 AndAlso p1.Height > 0 Then
            Dim rect As Rectangle = p1.RectangleToScreen(p1.ClientRectangle)
            Dim x As Integer = rect.Left + (rect.Width - Me.Width) \ 2
            Dim y As Integer = rect.Top + (rect.Height - Me.Height) \ 2

            Dim workArea As Rectangle = Screen.FromRectangle(rect).WorkingArea
            x = Math.Max(workArea.Left, Math.Min(x, workArea.Right - Me.Width))
            y = Math.Max(workArea.Top, Math.Min(y, workArea.Bottom - Me.Height))

            Me.Location = New Point(x, y)
        ElseIf Me.Owner IsNot Nothing AndAlso Not Me.Owner.IsDisposed Then
            Dim x As Integer = Me.Owner.Left + (Me.Owner.Width - Me.Width) \ 2
            Dim y As Integer = Me.Owner.Top + (Me.Owner.Height - Me.Height) \ 2

            Dim workArea As Rectangle = Screen.FromControl(Me.Owner).WorkingArea
            x = Math.Max(workArea.Left, Math.Min(x, workArea.Right - Me.Width))
            y = Math.Max(workArea.Top, Math.Min(y, workArea.Bottom - Me.Height))

            Me.Location = New Point(x, y)
        Else
            Dim workArea As Rectangle = Screen.PrimaryScreen.WorkingArea
            Me.Location = New Point(
                workArea.Left + (workArea.Width - Me.Width) \ 2,
                workArea.Top + (workArea.Height - Me.Height) \ 2
            )
        End If
    End Sub

    Private Sub CommissionSumRep_ParentChanged(sender As Object, e As EventArgs) Handles Me.ParentChanged
        If isUpdatingLayout Then Return
        CenterWithinPanel1()
        If Me.Visible Then
            EnsureBackgroundBlur()
        End If
    End Sub

    Private Sub CommissionSumRep_VisibleChanged(sender As Object, e As EventArgs) Handles Me.VisibleChanged
        If isUpdatingLayout Then Return
        If Me.Visible Then
            CenterWithinPanel1()
            EnsureBackgroundBlur()
        ElseIf backdropBox IsNot Nothing Then
            backdropBox.Visible = False
        End If
    End Sub

    Private Sub CommissionSumRep_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        RemoveBackgroundBlur()
    End Sub

    Private Sub CommissionSumRep_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.DoubleBuffered = True
        Connect()
        DateTimePicker1.MaxDate = Date.Now
        ComboBox1.SelectedIndex = 0
        generatecommission()
        commissiondata()
        CenterWithinPanel1()
        EnsureBackgroundBlur()
    End Sub

    Private Sub CommissionSumRep_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        CenterWithinPanel1()
        EnsureBackgroundBlur()
    End Sub

    Private Sub CommissionSumRep_Resize(sender As Object, e As EventArgs) Handles Me.Resize
        If isUpdatingLayout Then Return
        CenterWithinPanel1()
    End Sub

    Sub generatecommission()

        DataGridView1.Rows.Clear()

        str = "SELECT 
    A.Staffid,
    RTRIM(CONCAT(A.Fname, ' ', A.Lname, ' ', A.Extension)) AS Employeename,
    COUNT(B.TransactionNumber) AS [Count service],
    COALESCE(SUM(B.commission), 0) AS [Total Commission], B.ReceiveDate
FROM Staff_Tbl AS A
LEFT JOIN Commission_tbl AS B 
    ON A.Staffid = B.StaffId
WHERE A.Status = 'Active' and B.ServiceDate BETWEEN '" & DateTimePicker1.Value & "' and '" & DateTimePicker2.Value & "' and B.Status = '" & ComboBox1.Text & "'
GROUP BY 
    A.Staffid, 
    A.Fname, 
    A.Lname, 
    A.Extension,
	B.ReceiveDate;
;"
        cmd = New SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader
        While dr.Read
            DataGridView1.Rows.Add(dr.Item("Staffid"), dr.Item("Employeename"), dr.Item("Count service"), dr.Item("Total Commission"), "view", dr("ReceiveDate"))
        End While
        dr.Close()
        cmd.Dispose()

    End Sub

    Sub commissiondata()
        If ComboBox1.SelectedIndex = 0 Then
            DataGridView1.Columns(4).Visible = True
            DataGridView1.Columns(5).Visible = False
        Else
            DataGridView1.Columns(4).Visible = False
            DataGridView1.Columns(5).Visible = True
        End If
    End Sub

    Private Sub DateTimePicker1_ValueChanged(sender As Object, e As EventArgs) Handles DateTimePicker1.ValueChanged
        DateTimePicker2.MinDate = CDate(DateTimePicker1.Value)
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        generatecommission()
    End Sub

    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        commissionSummary.ShowDialog()
    End Sub

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick

        If e.ColumnIndex = 4 Then

            If ComboBox1.Text.Equals("Received", StringComparison.OrdinalIgnoreCase) Then
                MsgBox("This commission has already been received.", MsgBoxStyle.Information, "Information")
            Else

                Dim i As Integer = DataGridView1.CurrentRow.Index
                With CommissionStaff
                    .TextBox1.Text = DataGridView1.Item(0, i).Value
                    .TextBox2.Text = DataGridView1.Item(1, i).Value
                    .DateTimePicker1.Value = DateTimePicker1.Value
                    .DateTimePicker2.Value = DateTimePicker2.Value
                    .DateTimePicker1.Enabled = False
                    .DateTimePicker2.Enabled = False
                    .ShowDialog()
                End With
            End If

        End If
    End Sub

    Private Sub ComboBox1_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ComboBox1.SelectedIndexChanged
        generatecommission()
        commissiondata()
    End Sub

    Private Sub Button3_Click(sender As Object, e As EventArgs) Handles Button3.Click
        PaymentHistory.ShowDialog()
    End Sub
End Class