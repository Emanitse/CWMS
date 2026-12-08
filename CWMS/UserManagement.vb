Imports System.Data.Sql
Imports System.Data.SqlClient
Imports System.Drawing.Drawing2D
Imports System.IO

Public Class UserManagement
    Private Sub UserManagement_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        loadusers()

        For Each row As DataGridViewRow In DataGridView1.Rows
            row.Height = 50
        Next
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
        AddUser.loadusers()
        AddUser.AutoNumber()
        AddUser.loadsavebuttons()
        AddUser.ShowDialog()
    End Sub


    Private Sub DataGridView1_CellPainting(sender As Object, e As DataGridViewCellPaintingEventArgs) Handles DataGridView1.CellPainting
        ' Only apply to data rows in the "Role" column
        ' Skip column headers (RowIndex = -1) and row headers (ColumnIndex = -1)
        If e.RowIndex >= 0 AndAlso e.ColumnIndex >= 0 AndAlso DataGridView1.Columns(e.ColumnIndex).Name = "Role" Then
            ' Draw the cell background and bottom border normally, skipping default text
            e.Paint(e.CellBounds, DataGridViewPaintParts.Background Or DataGridViewPaintParts.Border Or DataGridViewPaintParts.SelectionBackground)

            Dim roleText As String = If(e.FormattedValue IsNot Nothing, e.FormattedValue.ToString().Trim(), "")
            If roleText <> "" Then
                ' 1. Choose badge color based on role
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

                ' 2. Calculate badge size based on the text
                Dim badgeFont As New Font("Segoe UI", 8.5F, FontStyle.Bold)
                Dim textSize As SizeF = e.Graphics.MeasureString(roleText, badgeFont)
                Dim badgeWidth As Integer = CInt(textSize.Width) + 18
                Dim badgeHeight As Integer = 24

                ' Position badge on the left (with padding) and vertically centered
                Dim badgeRect As New Rectangle(
                e.CellBounds.X + 8,
                e.CellBounds.Y + (e.CellBounds.Height - badgeHeight) \ 2,
                badgeWidth,
                badgeHeight
            )

                ' 3. Draw rounded pill rectangle
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias
                Using path As GraphicsPath = GetRoundedRect(badgeRect, 12)
                    Using brush As New SolidBrush(badgeColor)
                        e.Graphics.FillPath(brush, path)
                    End Using
                End Using

                ' 4. Draw white centered text inside the badge
                TextRenderer.DrawText(
                e.Graphics,
                roleText,
                badgeFont,
                badgeRect,
                Color.White,
                TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter
            )
            End If

            ' Prevent DataGridView from drawing plain text over the badge
            e.Handled = True
        End If
    End Sub

    ' Helper function to create rounded corners for the pill shape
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
                    .ShowDialog()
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
    End Sub
End Class