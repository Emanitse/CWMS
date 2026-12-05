Imports System.Data.SqlClient
Imports System.IO

Public Class Customer_Manager
    Private WithEvents btnExit As Button
    Private WithEvents txtSearch As TextBox
    Private lblSearch As Label
    Private backdropBox As PictureBox
    Private isUpdatingLayout As Boolean = False
    Private isBackdropCaptured As Boolean = False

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
                .Size = New Size(220, 24)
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

        If txtSearch IsNot Nothing AndAlso lblSearch IsNot Nothing Then
            Dim rightEdge As Integer = btnExit.Left - 12
            txtSearch.Width = Math.Max(120, Math.Min(240, rightEdge - Math.Max(120, If(Button1 IsNot Nothing, Button1.Right + 16, 120)) - 60))
            txtSearch.Location = New Point(Math.Max(80, rightEdge - txtSearch.Width), topY + ((btnExit.Height - txtSearch.Height) \ 2))
            lblSearch.Location = New Point(Math.Max(10, txtSearch.Left - lblSearch.Width - 6), topY + ((btnExit.Height - lblSearch.Height) \ 2))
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
                .Name = "CustomerManagerBackdropBlur",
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

    Private Sub Customer_Manager_ParentChanged(sender As Object, e As EventArgs) Handles Me.ParentChanged
        If isUpdatingLayout Then Return
        CenterWithinParent()
        If Me.Parent IsNot Nothing Then
            AddHandler Me.Parent.Resize, AddressOf ParentContainer_Resize
            EnsureBackgroundBlur()
        End If
    End Sub

    Private Sub Customer_Manager_Resize(sender As Object, e As EventArgs) Handles Me.Resize
        PositionTopBarControls()
    End Sub

    Private Sub Customer_Manager_VisibleChanged(sender As Object, e As EventArgs) Handles Me.VisibleChanged
        If isUpdatingLayout Then Return
        If Me.Visible AndAlso Me.Parent IsNot Nothing Then
            CenterWithinParent()
            EnsureBackgroundBlur()
        ElseIf Not Me.Visible AndAlso backdropBox IsNot Nothing Then
            backdropBox.Visible = False
        End If
    End Sub

    Private Sub Customer_Manager_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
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

    Private Sub Customer_Manager_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.DoubleBuffered = True
        InitializeExitButton()
        InitializeSearchBar()
        CenterWithinParent()
        EnsureBackgroundBlur()

        Connect()
        readcustomer()
    End Sub

    Private Sub txtSearch_TextChanged(sender As Object, e As EventArgs) Handles txtSearch.TextChanged
        readcustomer(txtSearch.Text.Trim())
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        With Customer_add
            .AutoNumber()
            .RecordNumber()
            .generateqrcode()
            .addregisterbutton()
            .add_vhcl_registerbutton()
            .readvehicle()
        End With
        Customer_add.ShowDialog()
        readcustomer(If(txtSearch IsNot Nothing, txtSearch.Text.Trim(), ""))
    End Sub

    Sub readcustomer(Optional ByVal searchKeyword As String = "")
        DataGridView1.Rows.Clear()

        If sqlconn Is Nothing Then
            Connect()
        End If

        Dim hasSearch As Boolean = Not String.IsNullOrWhiteSpace(searchKeyword)
        Dim whereClause As String = ""
        If hasSearch Then
            whereClause = "WHERE c.CID LIKE @Search " &
                          "OR c.Fname LIKE @Search " &
                          "OR c.Mname LIKE @Search " &
                          "OR c.Lname LIKE @Search " &
                          "OR c.Extension LIKE @Search " &
                          "OR c.ContactNumber LIKE @Search " &
                          "OR LTRIM(RTRIM(CONCAT(c.Fname, ' ', c.Mname, ' ', c.Lname, ' ', c.Extension))) LIKE @Search "
        End If

        Dim querySql As String = "SELECT c.CID, c.Fname, c.Mname, c.Lname, c.Extension, c.ContactNumber, " &
                               "COUNT(cv.CID) AS RegisteredVehicleCount " &
                               "FROM Customer_tbl AS c WITH (NOLOCK) " &
                               "LEFT JOIN vehicle_reg AS cv WITH (NOLOCK) ON c.CID = cv.CID " &
                               whereClause &
                               "GROUP BY c.CID, c.Fname, c.Mname, c.Lname, c.Extension, c.ContactNumber " &
                               "ORDER BY c.CID ASC"

        Using localConn As New SqlConnection(sqlconn.ConnectionString)
            Using cmdLocal As New SqlCommand(querySql, localConn)
                cmdLocal.CommandTimeout = 60
                If hasSearch Then
                    cmdLocal.Parameters.AddWithValue("@Search", "%" & searchKeyword & "%")
                End If
                localConn.Open()

                Using reader As SqlDataReader = cmdLocal.ExecuteReader()
                    While reader.Read()
                        Dim fullName As String = String.Join(" ", {
                            reader("Fname").ToString().Trim(),
                            reader("Mname").ToString().Trim(),
                            reader("Lname").ToString().Trim(),
                            reader("Extension").ToString().Trim()
                        }.Where(Function(part) Not String.IsNullOrWhiteSpace(part)))

                        DataGridView1.Rows.Add(
                            reader("CID"),
                            fullName,
                            reader("ContactNumber").ToString(),
                            reader("RegisteredVehicleCount"),
                            "Edit",
                            "Print ID",
                            "Delete"
                        )
                    End While
                End Using
            End Using
        End Using
    End Sub

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick
        If DataGridView1.CurrentRow Is Nothing OrElse e.RowIndex < 0 Then Return
        Dim i As Integer = DataGridView1.CurrentRow.Index
        Dim cidVal As String = DataGridView1.Item(0, i).Value.ToString()

        If e.ColumnIndex = 4 Then
            If sqlconn Is Nothing Then
                Connect()
            End If

            Dim editSql As String = "SELECT * FROM Customer_tbl WITH (NOLOCK) WHERE CID = @CID"
            Using localConn As New SqlConnection(sqlconn.ConnectionString)
                Using cmdEdit As New SqlCommand(editSql, localConn)
                    cmdEdit.CommandTimeout = 60
                    cmdEdit.Parameters.AddWithValue("@CID", cidVal)
                    localConn.Open()

                    Using reader As SqlDataReader = cmdEdit.ExecuteReader()
                        If reader.Read() Then
                            With Customer_add
                                .TextBox1.Text = reader("CID").ToString()
                                .TextBox2.Text = reader("Fname").ToString()
                                .TextBox3.Text = reader("Mname").ToString()
                                .TextBox4.Text = reader("Lname").ToString()
                                .TextBox5.Text = reader("Extension").ToString()
                                .TextBox10.Text = reader("ContactNumber").ToString()

                                If Not IsDBNull(reader("QRcode")) Then
                                    Dim qr() As Byte = CType(reader("QRcode"), Byte())
                                    Using ms As New MemoryStream(qr)
                                        .PictureBox1.Image = Image.FromStream(ms)
                                    End Using
                                End If

                                .addupdatebutton()
                            End With
                        End If
                    End Using
                End Using
            End Using

            Customer_add.cleartextbox2()
            Customer_add.ShowDialog()
            readcustomer(If(txtSearch IsNot Nothing, txtSearch.Text.Trim(), ""))
        ElseIf e.ColumnIndex = 5 Then
            PrintID.ShowDialog()
        End If
    End Sub
End Class