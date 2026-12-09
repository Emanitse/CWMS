Imports System.Data.Sql
Imports System.Data.SqlClient
Imports System.Drawing.Drawing2D
Imports System.IO
Imports System.Linq

Public Class UserManagement
    Private backdropBox As PictureBox
    Private backdropHost As Control
    Private isUpdatingLayout As Boolean = False
    Private isBackdropCaptured As Boolean = False
    Private isOpeningChildDialog As Boolean = False

    Private Function GetTargetHost() As Control
        If Me.Parent IsNot Nothing Then
            Return Me.Parent
        End If

        For Each dash As Dashboard In Application.OpenForms().OfType(Of Dashboard)()
            If dash IsNot Nothing AndAlso Not dash.IsDisposed AndAlso dash.Visible AndAlso dash.IsHandleCreated Then
                Dim p1 As Control = dash.Controls.Find("Panel1", True).FirstOrDefault()
                If p1 IsNot Nothing AndAlso Not p1.IsDisposed AndAlso p1.IsHandleCreated AndAlso p1.Visible AndAlso
                   p1.ClientSize.Width > 0 AndAlso p1.ClientSize.Height > 0 Then
                    Return p1
                End If
                Return dash
            End If
        Next

        Return Nothing
    End Function

    Private Sub CenterWithinHost()
        If isUpdatingLayout OrElse Me.IsDisposed OrElse Me.WindowState = FormWindowState.Maximized Then Return

        Dim host As Control = GetTargetHost()
        If host Is Nothing OrElse Not host.IsHandleCreated Then Return

        If Me.Parent IsNot Nothing Then
            Dim x As Integer = Math.Max(0, (host.ClientSize.Width - Me.Width) \ 2)
            Dim y As Integer = Math.Max(0, (host.ClientSize.Height - Me.Height) \ 2)
            Me.Location = New Point(x, y)
        Else
            Me.StartPosition = FormStartPosition.Manual
            Dim hostScreenRect As Rectangle = host.RectangleToScreen(host.ClientRectangle)
            Dim x As Integer = hostScreenRect.Left + (hostScreenRect.Width - Me.Width) \ 2
            Dim y As Integer = hostScreenRect.Top + (hostScreenRect.Height - Me.Height) \ 2

            Dim workArea As Rectangle = Screen.FromRectangle(hostScreenRect).WorkingArea
            x = Math.Max(workArea.Left, Math.Min(x, workArea.Right - Me.Width))
            y = Math.Max(workArea.Top, Math.Min(y, workArea.Bottom - Me.Height))

            Me.Location = New Point(x, y)
        End If
    End Sub

    Private Sub EnsureBackgroundBlur()
        If isUpdatingLayout OrElse Me.IsDisposed Then Return

        Dim host As Control = GetTargetHost()
        If host Is Nothing OrElse host.ClientSize.Width <= 0 OrElse host.ClientSize.Height <= 0 Then Return

        If backdropBox Is Nothing OrElse backdropHost IsNot host Then
            RemoveBackgroundBlur()
            backdropHost = host
            backdropBox = New PictureBox With {
                .Name = "UserManagementBackdropBlur",
                .Location = Point.Empty,
                .SizeMode = PictureBoxSizeMode.StretchImage
            }
            host.Controls.Add(backdropBox)
        End If

        backdropBox.Size = host.ClientSize

        If Not isBackdropCaptured Then
            isUpdatingLayout = True
            Try
                backdropBox.Visible = False
                If Me.Parent IsNot Nothing Then
                    Me.Visible = False
                End If

                Dim snap As New Bitmap(host.ClientSize.Width, host.ClientSize.Height)
                host.DrawToBitmap(snap, New Rectangle(0, 0, snap.Width, snap.Height))

                Dim smallW As Integer = Math.Max(1, snap.Width \ 6)
                Dim smallH As Integer = Math.Max(1, snap.Height \ 6)
                Dim blurred As New Bitmap(snap.Width, snap.Height)

                Using smallBmp As New Bitmap(smallW, smallH)
                    Using gSmall As Graphics = Graphics.FromImage(smallBmp)
                        gSmall.InterpolationMode = InterpolationMode.HighQualityBilinear
                        gSmall.DrawImage(snap, 0, 0, smallW, smallH)
                    End Using

                    Using gBlur As Graphics = Graphics.FromImage(blurred)
                        gBlur.InterpolationMode = InterpolationMode.HighQualityBicubic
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
                If Me.Parent IsNot Nothing Then
                    Me.Visible = True
                End If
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
            If backdropHost IsNot Nothing AndAlso Not backdropHost.IsDisposed AndAlso backdropHost.Controls.Contains(backdropBox) Then
                backdropHost.Controls.Remove(backdropBox)
            End If
            If backdropBox.Image IsNot Nothing Then
                backdropBox.Image.Dispose()
            End If
            backdropBox.Dispose()
            backdropBox = Nothing
        End If
        backdropHost = Nothing
    End Sub

    Private Sub HostContainer_Resize(sender As Object, e As EventArgs)
        If isUpdatingLayout Then Return
        CenterWithinHost()
        If backdropBox IsNot Nothing AndAlso backdropHost IsNot Nothing Then
            backdropBox.Size = backdropHost.ClientSize
        End If
    End Sub

    Private Sub UserManagement_ParentChanged(sender As Object, e As EventArgs) Handles Me.ParentChanged
        If isUpdatingLayout Then Return
        RemoveBackgroundBlur()
        CenterWithinHost()
        If Me.Parent IsNot Nothing Then
            AddHandler Me.Parent.Resize, AddressOf HostContainer_Resize
            EnsureBackgroundBlur()
        End If
    End Sub

    Private Sub UserManagement_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.DoubleBuffered = True
        Connect()
        loadusers()
        CenterWithinHost()
        EnsureBackgroundBlur()

        For Each row As DataGridViewRow In DataGridView1.Rows
            row.Height = 50
        Next
    End Sub

    Private Sub UserManagement_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        CenterWithinHost()
        isBackdropCaptured = False
        EnsureBackgroundBlur()
        CenterWithinHost()
    End Sub

    Private Sub UserManagement_VisibleChanged(sender As Object, e As EventArgs) Handles Me.VisibleChanged
        If isUpdatingLayout Then Return
        If Me.Visible Then
            CenterWithinHost()
            EnsureBackgroundBlur()
        ElseIf backdropBox IsNot Nothing Then
            backdropBox.Visible = False
        End If
    End Sub

    Private Sub UserManagement_Resize(sender As Object, e As EventArgs) Handles Me.Resize
        CenterWithinHost()
    End Sub

    Private Sub UserManagement_Deactivate(sender As Object, e As EventArgs) Handles Me.Deactivate
        If isUpdatingLayout OrElse isOpeningChildDialog OrElse Me.IsDisposed Then Return
        If AddUser.Visible Then Return
        Me.Close()
    End Sub

    Private Sub UserManagement_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        RemoveBackgroundBlur()
    End Sub

    Sub loadusers()
        DataGridView1.Rows.Clear()
        str = "Select * from Users Order by  UserID ASC"
        cmd = New SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader
        While dr.Read
            DataGridView1.Rows.Add(dr.Item("UserID"), dr.Item("Username"), dr.Item("Password"), dr.Item("Fname") + " " +
                                   dr("Mname").ToString().Trim().Substring(0, 1).ToUpper() & ". " + dr("Lname"), dr("Userlevel"), dr("Userimage"), My.Resources.edit_square_24dp_2854C5_FILL0_wght400_GRAD0_opsz24, My.Resources.delete_24dp_2854C5_FILL0_wght400_GRAD0_opsz24)
        End While
        dr.Close()
        cmd.Dispose()

        For Each row As DataGridViewRow In DataGridView1.Rows
            row.Height = 50
        Next
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        isOpeningChildDialog = True
        Try
            AddUser.loadusers()
            AddUser.AutoNumber()
            AddUser.loadsavebuttons()
            AddUser.ShowDialog(Me)
        Finally
            isOpeningChildDialog = False
            If Not Me.IsDisposed AndAlso Me.Visible Then
                Me.Activate()
            End If
        End Try
    End Sub

    Private Sub DataGridView1_CellPainting(sender As Object, e As DataGridViewCellPaintingEventArgs) Handles DataGridView1.CellPainting
        If e.RowIndex >= 0 AndAlso e.ColumnIndex >= 0 AndAlso DataGridView1.Columns(e.ColumnIndex).Name = "Role" Then
            e.Paint(e.CellBounds, DataGridViewPaintParts.Background Or DataGridViewPaintParts.Border Or DataGridViewPaintParts.SelectionBackground)

            Dim roleText As String = If(e.FormattedValue IsNot Nothing, e.FormattedValue.ToString().Trim(), "")
            If roleText <> "" Then
                Dim badgeColor As Color
                Select Case roleText.ToLower()
                    Case "cashier"
                        badgeColor = Color.Orange
                    Case "owner"
                        badgeColor = Color.CornflowerBlue
                    Case "admin"
                        badgeColor = Color.MediumSeaGreen
                    Case "superadmin"
                        badgeColor = Color.MediumPurple
                    Case Else
                        badgeColor = Color.Gray
                End Select

                Using badgeFont As New Font("Segoe UI", 8.5F, FontStyle.Bold)
                    Dim textSize As SizeF = e.Graphics.MeasureString(roleText, badgeFont)
                    Dim badgeWidth As Integer = CInt(textSize.Width) + 18
                    Dim badgeHeight As Integer = 24

                    Dim badgeRect As New Rectangle(
                        e.CellBounds.X + 8,
                        e.CellBounds.Y + (e.CellBounds.Height - badgeHeight) \ 2,
                        badgeWidth,
                        badgeHeight
                    )

                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
                    Using path As GraphicsPath = GetRoundedRect(badgeRect, 12)
                        Using brush As New SolidBrush(badgeColor)
                            e.Graphics.FillPath(brush, path)
                        End Using
                    End Using

                    TextRenderer.DrawText(
                        e.Graphics,
                        roleText,
                        badgeFont,
                        badgeRect,
                        Color.White,
                        TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter
                    )
                End Using
            End If

            e.Handled = True
        End If
    End Sub

    Private Function GetRoundedRect(rect As Rectangle, radius As Integer) As GraphicsPath
        Dim path As New GraphicsPath()
        Dim d As Integer = radius * 2
        path.AddArc(rect.X, rect.Y, d, d, 180, 90)
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90)
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90)
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90)
        path.CloseFigure()
        Return path
    End Function

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick
        isOpeningChildDialog = True
        Try
            AddUser.loadusers()
            Dim i As Integer = DataGridView1.CurrentRow.Index
            Dim img() As Byte
            If e.ColumnIndex = 6 Then
                If Userlevel = "Manager" And DataGridView1.Item(4, i).Value = "SuperAdmin" Then
                    MsgBox("Cannot Edit SuperAdmin Account", MsgBoxStyle.Critical)
                ElseIf Userlevel = "Manager" And DataGridView1.Item(4, i).Value = "Owner" Then
                    MsgBox("Cannot Edit Owner Account", MsgBoxStyle.Critical)
                ElseIf Userlevel = "Manager" And DataGridView1.Item(4, i).Value = "Manager" And UserID <> DataGridView1.Item(0, i).Value Then
                    MsgBox("Cannot Edit Other Manager Account", MsgBoxStyle.Critical)
                ElseIf Userlevel = "Owner" And DataGridView1.Item(4, i).Value = "SuperAdmin" Then
                    MsgBox("Cannot Edit SuperAdmin Account", MsgBoxStyle.Critical)
                ElseIf Userlevel = "Owner" And DataGridView1.Item(4, i).Value = "Manager" Then
                    MsgBox("Cannot Edit Manager Account", MsgBoxStyle.Critical)
                ElseIf Userlevel = "Owner" And DataGridView1.Item(4, i).Value = "Owner" And UserID <> DataGridView1.Item(0, i).Value Then
                    MsgBox("Cannot Edit Other Owner Account", MsgBoxStyle.Critical)
                Else
                    With AddUser
                        .TextBox1.Text = DataGridView1.Item(0, i).Value
                        str = "Select * from Users where UserID = '" & .TextBox1.Text & "'"
                        cmd = New SqlCommand(str, sqlconn)
                        dr = cmd.ExecuteReader
                        If dr.Read Then
                            .TextBox2.Text = dr.Item("Fname")
                            .TextBox3.Text = dr.Item("Mname")
                            .TextBox4.Text = dr.Item("Lname")
                            .TextBox5.Text = dr.Item("Suffix")
                            .TextBox6.Text = dr.Item("Username")
                            .ComboBox1.Text = dr.Item("Userlevel")
                            img = dr("UserImage")
                            Dim ms As New MemoryStream(img)
                            .PictureBox1.Image = Image.FromStream(ms)
                        End If
                        dr.Close()
                        cmd.Dispose()
                        .loadupdatebuttons()
                        .ShowDialog(Me)
                    End With
                End If
            ElseIf e.ColumnIndex = 7 Then
                If Userlevel = "Manager" And DataGridView1.Item(4, i).Value = "SuperAdmin" Then
                    MsgBox("Cannot Delete SuperAdmin Account", MsgBoxStyle.Critical)
                ElseIf Userlevel = "Manager" And DataGridView1.Item(4, i).Value = "Owner" Then
                    MsgBox("Cannot Delete Owner Account", MsgBoxStyle.Critical)
                ElseIf Userlevel = "Manager" And DataGridView1.Item(4, i).Value = "Manager" And UserID <> DataGridView1.Item(0, i).Value Then
                    MsgBox("Cannot Delete Other Manager Account", MsgBoxStyle.Critical)
                ElseIf Userlevel = "Owner" And DataGridView1.Item(4, i).Value = "SuperAdmin" Then
                    MsgBox("Cannot Delete SuperAdmin Account", MsgBoxStyle.Critical)
                ElseIf Userlevel = "Owner" And DataGridView1.Item(4, i).Value = "Manager" Then
                    MsgBox("Cannot Delete Manager Account", MsgBoxStyle.Critical)
                ElseIf Userlevel = "Owner" And DataGridView1.Item(4, i).Value = "Owner" And UserID <> DataGridView1.Item(0, i).Value Then
                    MsgBox("Cannot Delete Other Owner Account", MsgBoxStyle.Critical)
                ElseIf UserID = DataGridView1.Item(0, i).Value Then
                    MsgBox("Cannot Delete Your Own Account", MsgBoxStyle.Critical)
                Else
                    If MsgBox("Are you sure you want to delete this user?", MsgBoxStyle.YesNo + MsgBoxStyle.Question, "Delete User") = MsgBoxResult.Yes Then
                        str = "Delete from Users where UserID = '" & DataGridView1.Item(0, i).Value & "'"
                        cmd = New SqlCommand(str, sqlconn)
                        cmd.ExecuteNonQuery()
                        cmd.Dispose()
                        loadusers()
                    End If
                End If
            End If
        Finally
            isOpeningChildDialog = False
            If Not Me.IsDisposed AndAlso Me.Visible Then
                Me.Activate()
            End If
        End Try
    End Sub
End Class