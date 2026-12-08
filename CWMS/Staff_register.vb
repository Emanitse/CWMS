Imports System.Data.SqlClient
Imports ZKFPEngXControl
Imports System.Runtime.InteropServices
Imports System.IO
Imports System.Drawing

Public Class Staff_register
    Private WithEvents AxZKFPEngX1 As ZKFPEngXControl.ZKFPEngX
    Private WithEvents btnExit As System.Windows.Forms.Button
    Private WithEvents txtSearch As System.Windows.Forms.TextBox
    Private lblSearch As System.Windows.Forms.Label

    Private backdropBox As PictureBox
    Private isUpdatingLayout As Boolean = False
    Private isBackdropCaptured As Boolean = False
    Private activeBaseQuery As String = "SELECT Staffid, Fname, Mname, Lname, Extension, Address, Position, Status, Date_Start, Date_End FROM Staff_Tbl WITH (NOLOCK) WHERE Status = 'Active' ORDER BY Staffid ASC"

    Private strTemplate As String = ""

    Public empid As String
    Public fingercount As Integer = 0
    Public nextcount As Integer = 0

    Private Sub InitializeSearchBar()
        If lblSearch Is Nothing Then
            lblSearch = New System.Windows.Forms.Label With {
                .Name = "lblSearch",
                .Text = "Search:",
                .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
                .AutoSize = True,
                .TabStop = False
            }
            Me.Controls.Add(lblSearch)
        End If

        If txtSearch Is Nothing Then
            txtSearch = New System.Windows.Forms.TextBox With {
                .Name = "txtSearch",
                .Font = New Font("Segoe UI", 9.0F, FontStyle.Regular),
                .Size = New Size(210, 24)
            }
            Me.Controls.Add(txtSearch)
        End If

        lblSearch.BringToFront()
        txtSearch.BringToFront()
        PositionTopBarControls()
    End Sub

    Private Sub InitializeExitButton()
        If btnExit IsNot Nothing Then
            PositionTopBarControls()
            Return
        End If

        btnExit = New System.Windows.Forms.Button With {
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

        If txtSearch IsNot Nothing AndAlso lblSearch IsNot Nothing Then
            Dim rightEdge As Integer = btnExit.Left - 12
            Dim minLeft As Integer = Math.Max(120, If(Button4 IsNot Nothing, Button4.Right + 16, 120))
            txtSearch.Width = Math.Max(110, Math.Min(220, rightEdge - minLeft - 56))
            txtSearch.Location = New Point(Math.Max(80, rightEdge - txtSearch.Width), topY + ((btnExit.Height - txtSearch.Height) \ 2))
            lblSearch.Location = New Point(Math.Max(10, txtSearch.Left - lblSearch.Width - 6), topY + ((btnExit.Height - lblSearch.Height) \ 2))
        End If
    End Sub

    Private Sub FitFormToDataGridView()
        If DataGridView1 Is Nothing Then Return

        Me.WindowState = FormWindowState.Normal
        DataGridView1.Anchor = AnchorStyles.Top Or AnchorStyles.Left

        Dim padLeft As Integer = Math.Max(12, DataGridView1.Left)
        Dim padRight As Integer = Math.Max(12, DataGridView1.Left)
        Dim padBottom As Integer = Math.Max(12, DataGridView1.Left)
        Dim minTopForGrid As Integer = Math.Max(48, DataGridView1.Top)

        For Each ctrl As System.Windows.Forms.Control In Me.Controls
            If ctrl IsNot DataGridView1 AndAlso ctrl IsNot backdropBox AndAlso ctrl IsNot btnExit AndAlso ctrl.Visible Then
                If ctrl.Bottom + 8 > minTopForGrid Then
                    minTopForGrid = ctrl.Bottom + 8
                End If
            End If
        Next

        If btnExit IsNot Nothing AndAlso btnExit.Visible Then
            minTopForGrid = Math.Max(minTopForGrid, btnExit.Bottom + 8)
        End If

        If DataGridView1.Top < minTopForGrid Then
            DataGridView1.Top = minTopForGrid
        End If

        Dim targetWidth As Integer = Math.Max(DataGridView1.Left + DataGridView1.Width + padRight, 120)
        Dim targetHeight As Integer = Math.Max(DataGridView1.Top + DataGridView1.Height + padBottom, 120)

        If Me.Parent IsNot Nothing AndAlso Me.Parent.ClientSize.Width > 0 AndAlso Me.Parent.ClientSize.Height > 0 Then
            Dim maxW As Integer = Math.Max(300, Me.Parent.ClientSize.Width - 24)
            Dim maxH As Integer = Math.Max(240, Me.Parent.ClientSize.Height - 24)

            If targetWidth > maxW Then
                DataGridView1.Width = Math.Max(200, maxW - DataGridView1.Left - padRight)
                targetWidth = DataGridView1.Left + DataGridView1.Width + padRight
            End If

            If targetHeight > maxH Then
                DataGridView1.Height = Math.Max(140, maxH - DataGridView1.Top - padBottom)
                targetHeight = DataGridView1.Top + DataGridView1.Height + padBottom
            End If
        End If

        Dim fittedSize As New Size(Math.Max(300, targetWidth), Math.Max(240, targetHeight))
        Me.MinimumSize = fittedSize
        Me.MaximumSize = fittedSize
        Me.Size = fittedSize
        PositionTopBarControls()
    End Sub

    Private Sub CenterWithinParent()
        If Me.Parent Is Nothing Then Return

        FitFormToDataGridView()

        Dim x As Integer = Math.Max(0, (Me.Parent.ClientSize.Width - Me.Width) \ 2)
        Dim y As Integer = Math.Max(0, (Me.Parent.ClientSize.Height - Me.Height) \ 2)
        Me.Location = New Point(x, y)
    End Sub

    Private Sub EnsureBackgroundBlur()
        If isUpdatingLayout OrElse Me.Parent Is Nothing Then Return
        If Me.Parent.ClientSize.Width <= 0 OrElse Me.Parent.ClientSize.Height <= 0 Then Return

        If backdropBox Is Nothing Then
            backdropBox = New PictureBox With {
                .Name = "StaffRegisterBackdropBlur",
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

    Private Sub Staff_register_ParentChanged(sender As Object, e As EventArgs) Handles Me.ParentChanged
        If isUpdatingLayout Then Return
        CenterWithinParent()
        If Me.Parent IsNot Nothing Then
            AddHandler Me.Parent.Resize, AddressOf ParentContainer_Resize
            EnsureBackgroundBlur()
        End If
    End Sub

    Private Sub Staff_register_Resize(sender As Object, e As EventArgs) Handles Me.Resize
        PositionTopBarControls()
    End Sub

    Private Sub Staff_register_VisibleChanged(sender As Object, e As EventArgs) Handles Me.VisibleChanged
        If isUpdatingLayout Then Return
        If Me.Visible AndAlso Me.Parent IsNot Nothing Then
            CenterWithinParent()
            EnsureBackgroundBlur()
        ElseIf Not Me.Visible AndAlso backdropBox IsNot Nothing Then
            backdropBox.Visible = False
        End If
    End Sub

    Private Sub Staff_register_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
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

    Private Sub Staff_register_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.WindowState = FormWindowState.Normal
        Me.AutoScaleMode = AutoScaleMode.None
        Me.DoubleBuffered = True
        InitializeExitButton()
        InitializeSearchBar()
        CenterWithinParent()
        EnsureBackgroundBlur()

        Connect()
        readEmployee(activeBaseQuery)
    End Sub

    Private Sub txtSearch_TextChanged(sender As Object, e As EventArgs) Handles txtSearch.TextChanged
        readEmployee(activeBaseQuery, txtSearch.Text.Trim())
    End Sub

    Sub readEmployee(ByVal sortquery As String, Optional ByVal searchKeyword As String = "")
        activeBaseQuery = sortquery
        DataGridView1.Rows.Clear()

        If sqlconn Is Nothing OrElse String.IsNullOrWhiteSpace(sqlconn.ConnectionString) Then
            Connect()
        End If

        Dim safeQuery As String = System.Text.RegularExpressions.Regex.Replace(
            sortquery,
            "SELECT\s+\*\s+FROM\s+Staff_Tbl",
            "SELECT Staffid, Fname, Mname, Lname, Extension, Address, Position, Status, Date_Start, Date_End FROM Staff_Tbl WITH (NOLOCK)",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase
        )

        Dim keyword As String = searchKeyword.Trim().ToLowerInvariant()

        Using localConn As New SqlClient.SqlConnection(sqlconn.ConnectionString)
            Using cmdLocal As New SqlClient.SqlCommand(safeQuery, localConn)
                cmdLocal.CommandTimeout = 60
                localConn.Open()

                Using dr As SqlClient.SqlDataReader = cmdLocal.ExecuteReader()
                    While dr.Read()
                        Dim dateend As String = If(IsDBNull(dr("Date_End")), "", dr("Date_End").ToString())

                        Dim datestartStr As String = ""
                        If Not IsDBNull(dr("Date_Start")) Then
                            Dim parsedStart As DateTime
                            If DateTime.TryParse(dr("Date_Start").ToString(), parsedStart) Then
                                datestartStr = parsedStart.ToString("MM/dd/yyyy")
                            End If
                        End If

                        Dim fullName As String = String.Join(" ", {
                            dr("Fname").ToString().Trim(),
                            dr("Mname").ToString().Trim(),
                            dr("Lname").ToString().Trim(),
                            dr("Extension").ToString().Trim()
                        }.Where(Function(p) Not String.IsNullOrWhiteSpace(p)))

                        Dim staffIdStr As String = dr("staffid").ToString().Trim()
                        Dim addressStr As String = dr("Address").ToString().Trim()
                        Dim positionStr As String = dr("Position").ToString().Trim()
                        Dim statusStr As String = dr("Status").ToString().Trim()

                        If Not String.IsNullOrEmpty(keyword) Then
                            Dim matches As Boolean =
                                staffIdStr.ToLowerInvariant().Contains(keyword) OrElse
                                fullName.ToLowerInvariant().Contains(keyword) OrElse
                                addressStr.ToLowerInvariant().Contains(keyword) OrElse
                                positionStr.ToLowerInvariant().Contains(keyword) OrElse
                                statusStr.ToLowerInvariant().Contains(keyword)

                            If Not matches Then Continue While
                        End If

                        DataGridView1.Rows.Add(
                            staffIdStr,
                            fullName,
                            addressStr,
                            positionStr,
                            statusStr,
                            datestartStr,
                            dateend,
                            "view"
                        )
                    End While
                End Using
            End Using
        End Using
    End Sub

    Private Sub SetExtensionSelection(ByVal targetForm As Staff_add, ByVal rawExtension As Object)
        If targetForm.cb_ext.Items.Count = 0 Then
            targetForm.load_extensions()
        End If

        Dim extVal As String = If(rawExtension Is Nothing OrElse IsDBNull(rawExtension), "", rawExtension.ToString().Trim())
        If extVal.Length = 0 Then
            targetForm.cb_ext.SelectedIndex = 0
            Return
        End If

        Dim idx As Integer = targetForm.cb_ext.FindStringExact(extVal)
        If idx >= 0 Then
            targetForm.cb_ext.SelectedIndex = idx
        Else
            targetForm.cb_ext.Items.Add(extVal)
            targetForm.cb_ext.SelectedItem = extVal
        End If
    End Sub

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick
        If DataGridView1.CurrentRow Is Nothing OrElse e.RowIndex < 0 Then Return
        Dim i As Integer = DataGridView1.CurrentRow.Index

        If e.ColumnIndex = 7 Then
            With Staff_add
                Dim img As Byte()
                str = "Select * from Staff_Tbl where staffid = '" & DataGridView1.Item(0, i).Value & "'"
                cmd = New SqlCommand(str, sqlconn)
                dr = cmd.ExecuteReader
                While dr.Read
                    .Txt_EmpID.Text = dr("staffid")
                    .txt_fname.Text = dr("Fname")
                    .txt_mname.Text = dr("Mname")
                    .txt_lname.Text = dr("Lname")
                    SetExtensionSelection(Staff_add, dr("Extension"))
                    .txt_address.Text = dr("Address")
                    .cb_position.Text = dr("Position")
                    .cb_status.Text = dr("Status")
                    .dtp_datestart.Value = CDate(dr("Date_Start").ToString())
                    img = dr("Emp_image")
                    Dim ms1 As New MemoryStream(img)
                    .pb_empimage.Image = System.Drawing.Image.FromStream(ms1)
                End While
                dr.Close()
                cmd.Dispose()

                .cb_status.Enabled = True
                .addupdatebutton()
                .ShowDialog()
            End With
            readEmployee(activeBaseQuery, If(txtSearch IsNot Nothing, txtSearch.Text.Trim(), ""))
        End If
    End Sub

    Private Sub Panel1_Paint(sender As Object, e As PaintEventArgs)

    End Sub

    Private Sub ComboBox1_SelectedIndexChanged(sender As Object, e As EventArgs)

    End Sub

    Private Sub Button1_Click_1(sender As Object, e As EventArgs) Handles Button1.Click
        With Staff_add
            .cb_status.Enabled = False
            .addsavebutton()
            .clearall()
            .AutoNumber()
            .ShowDialog()
        End With
        readEmployee(activeBaseQuery, If(txtSearch IsNot Nothing, txtSearch.Text.Trim(), ""))
    End Sub

    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        readEmployee("Select * from Staff_Tbl order by Staffid ASC", If(txtSearch IsNot Nothing, txtSearch.Text.Trim(), ""))
    End Sub

    Private Sub Button3_Click(sender As Object, e As EventArgs) Handles Button3.Click
        readEmployee("Select * from Staff_Tbl where Status = 'Active' order by Staffid ASC", If(txtSearch IsNot Nothing, txtSearch.Text.Trim(), ""))
    End Sub

    Private Sub Button4_Click(sender As Object, e As EventArgs) Handles Button4.Click
        readEmployee("Select * from Staff_Tbl where Status = 'Resign' order by Staffid ASC", If(txtSearch IsNot Nothing, txtSearch.Text.Trim(), ""))
    End Sub
End Class