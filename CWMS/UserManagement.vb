Imports System.Data.Sql
Imports System.Data.SqlClient
Imports System.Drawing.Drawing2D
Imports System.IO
Imports System.Linq

Public Class UserManagement
    Private WithEvents txtSearch As TextBox
    Private lblSearch As Label

    Private backdropBox As PictureBox
    Private backdropHost As Control
    Private isUpdatingLayout As Boolean = False
    Private isBackdropCaptured As Boolean = False
    Private isOpeningChildDialog As Boolean = False
    Private hookedButtons As New List(Of ButtonBase)()

    Private Sub InitializeSearchBar()
        If lblSearch Is Nothing Then
            lblSearch = New Label With {
                .Name = "lblSearch",
                .Text = "Search:",
                .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
                .AutoSize = True,
                .TabStop = False
            }
            Me.Controls.Add(lblSearch)
        End If

        If txtSearch Is Nothing Then
            txtSearch = New TextBox With {
                .Name = "txtSearch",
                .Font = New Font("Segoe UI", 9.0F, FontStyle.Regular),
                .Size = New Size(190, 24)
            }
            Me.Controls.Add(txtSearch)
        End If

        lblSearch.BringToFront()
        txtSearch.BringToFront()
        PositionSearchBar()
    End Sub

    Private Sub PositionSearchBar()
        If lblSearch Is Nothing OrElse txtSearch Is Nothing Then Return

        Dim refBtn As Button = Button1
        Dim rowTop As Integer = If(refBtn IsNot Nothing, refBtn.Top, 12)
        Dim rowHeight As Integer = If(refBtn IsNot Nothing AndAlso refBtn.Height > 0, refBtn.Height, 24)

        Dim rightEdge As Integer = Me.ClientSize.Width - 12
        If DataGridView1 IsNot Nothing AndAlso DataGridView1.Visible Then
            rightEdge = Math.Min(rightEdge, DataGridView1.Right)
        End If

        Dim minLeftForBox As Integer = If(refBtn IsNot Nothing, refBtn.Right + 58, 140)
        Dim desiredWidth As Integer = 190
        Dim maxAvailableWidth As Integer = rightEdge - minLeftForBox

        If maxAvailableWidth >= 80 Then
            txtSearch.Visible = True
            lblSearch.Visible = True
            txtSearch.Width = Math.Min(desiredWidth, maxAvailableWidth)
            txtSearch.Left = rightEdge - txtSearch.Width
            txtSearch.Top = rowTop + ((rowHeight - txtSearch.Height) \ 2)

            lblSearch.Left = Math.Max(12, txtSearch.Left - lblSearch.Width - 6)
            lblSearch.Top = rowTop + ((rowHeight - lblSearch.Height) \ 2)
        Else
            txtSearch.Visible = False
            lblSearch.Visible = False
        End If
    End Sub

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

        PositionSearchBar()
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

    Private Sub HookExternalButtons()
        UnhookExternalButtons()

        Dim roots As New List(Of Control)()

        If Me.Parent IsNot Nothing Then
            roots.Add(Me.Parent)
        End If

        For Each dash As Dashboard In Application.OpenForms().OfType(Of Dashboard)()
            If dash IsNot Nothing AndAlso Not dash.IsDisposed AndAlso Not roots.Contains(dash) Then
                roots.Add(dash)
            End If
        Next

        For Each root As Control In roots
            RegisterButtonsRecursive(root)
        Next
    End Sub

    Private Sub RegisterButtonsRecursive(container As Control)
        If container Is Nothing OrElse container.IsDisposed Then Return

        For Each ctrl As Control In container.Controls
            If ctrl Is Me OrElse ctrl Is backdropBox Then Continue For
            If IsDescendantOf(ctrl, Me) Then Continue For

            Dim btn As ButtonBase = TryCast(ctrl, ButtonBase)
            If btn IsNot Nothing AndAlso Not hookedButtons.Contains(btn) Then
                AddHandler btn.Click, AddressOf ExternalButton_Click
                hookedButtons.Add(btn)
            End If

            If ctrl.HasChildren Then
                RegisterButtonsRecursive(ctrl)
            End If
        Next
    End Sub

    Private Sub UnhookExternalButtons()
        For Each btn As ButtonBase In hookedButtons
            If btn IsNot Nothing AndAlso Not btn.IsDisposed Then
                RemoveHandler btn.Click, AddressOf ExternalButton_Click
            End If
        Next
        hookedButtons.Clear()
    End Sub

    Private Function IsDescendantOf(child As Control, ancestor As Control) As Boolean
        Dim current As Control = child?.Parent
        While current IsNot Nothing
            If current Is ancestor Then Return True
            current = current.Parent
        End While
        Return False
    End Function

    Private Sub CloseAndRestoreDashboard()
        UnhookExternalButtons()
        RemoveBackgroundBlur()

        If Application.OpenForms().OfType(Of Dashboard)().Any() Then
            Dashboard.Time.Show()
            Dashboard.Dts.Show()
            Dashboard.loadslots()
        End If

        Me.Close()
    End Sub

    Private Sub ExternalButton_Click(sender As Object, e As EventArgs)
        If isUpdatingLayout OrElse isOpeningChildDialog OrElse Me.IsDisposed OrElse Not Me.Visible Then Return
        CloseAndRestoreDashboard()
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
            RemoveHandler Me.Parent.Resize, AddressOf HostContainer_Resize
            AddHandler Me.Parent.Resize, AddressOf HostContainer_Resize
            EnsureBackgroundBlur()
        End If
        HookExternalButtons()
    End Sub

    Private Sub UserManagement_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.DoubleBuffered = True
        Connect()
        InitializeSearchBar()
        loadusers()
        CenterWithinHost()
        EnsureBackgroundBlur()
        HookExternalButtons()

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
            HookExternalButtons()
        ElseIf backdropBox IsNot Nothing Then
            backdropBox.Visible = False
        End If
    End Sub

    Private Sub UserManagement_Resize(sender As Object, e As EventArgs) Handles Me.Resize
        CenterWithinHost()
        PositionSearchBar()
    End Sub

    Private Sub UserManagement_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        If Me.Parent IsNot Nothing Then
            RemoveHandler Me.Parent.Resize, AddressOf HostContainer_Resize
        End If
        UnhookExternalButtons()
        RemoveBackgroundBlur()
    End Sub

    Private Sub txtSearch_TextChanged(sender As Object, e As EventArgs) Handles txtSearch.TextChanged
        loadusers(txtSearch.Text.Trim())
    End Sub

    Sub loadusers(Optional ByVal searchKeyword As String = "")
        DataGridView1.Rows.Clear()
        If sqlconn Is Nothing OrElse String.IsNullOrWhiteSpace(sqlconn.ConnectionString) Then
            Connect()
        End If

        Dim keyword As String = searchKeyword.Trim().ToLowerInvariant()
        Dim querySql As String = "SELECT * FROM Users ORDER BY UserID ASC"

        Using localConn As New SqlConnection(sqlconn.ConnectionString)
            Using cmdLocal As New SqlCommand(querySql, localConn)
                cmdLocal.CommandTimeout = 30
                localConn.Open()

                Using reader As SqlDataReader = cmdLocal.ExecuteReader()
                    While reader.Read()
                        Dim userIdStr As String = If(IsDBNull(reader("UserID")), "", reader("UserID").ToString().Trim())
                        Dim userNameStr As String = If(IsDBNull(reader("Username")), "", reader("Username").ToString().Trim())
                        Dim fnameStr As String = If(IsDBNull(reader("Fname")), "", reader("Fname").ToString().Trim())
                        Dim mnameStr As String = If(IsDBNull(reader("Mname")), "", reader("Mname").ToString().Trim())
                        Dim lnameStr As String = If(IsDBNull(reader("Lname")), "", reader("Lname").ToString().Trim())
                        Dim userLevelStr As String = If(IsDBNull(reader("Userlevel")), "", reader("Userlevel").ToString().Trim())

                        Dim middleInitial As String = If(mnameStr.Length > 0, mnameStr.Substring(0, 1).ToUpper() & ". ", "")
                        Dim displayName As String = String.Join(" ", {fnameStr, middleInitial.Trim(), lnameStr}.Where(Function(p) Not String.IsNullOrWhiteSpace(p)))

                        If Not String.IsNullOrEmpty(keyword) Then
                            Dim matches As Boolean =
                                userIdStr.ToLowerInvariant().Contains(keyword) OrElse
                                userNameStr.ToLowerInvariant().Contains(keyword) OrElse
                                displayName.ToLowerInvariant().Contains(keyword) OrElse
                                userLevelStr.ToLowerInvariant().Contains(keyword)

                            If Not matches Then Continue While
                        End If

                        DataGridView1.Rows.Add(
                            reader.Item("UserID"),
                            reader.Item("Username"),
                            reader.Item("Password"),
                            displayName,
                            reader.Item("Userlevel"),
                            reader.Item("Userimage"),
                            My.Resources.edit_square_24dp_2854C5_FILL0_wght400_GRAD0_opsz24,
                            My.Resources.delete_24dp_2854C5_FILL0_wght400_GRAD0_opsz24
                        )
                    End While
                End Using
            End Using
        End Using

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
                loadusers(If(txtSearch IsNot Nothing, txtSearch.Text.Trim(), ""))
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
        If e.RowIndex < 0 Then Return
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
                            .ComboBox5.Text = dr.Item("Suffix")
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
                        loadusers(If(txtSearch IsNot Nothing, txtSearch.Text.Trim(), ""))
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