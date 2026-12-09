Imports System.Data.SqlClient
Imports System.IO

Public Class Customer_Manager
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
                .Size = New Size(190, 24)
            }
            Me.Controls.Add(txtSearch)
        End If

        lblSearch.BringToFront()
        txtSearch.BringToFront()
        PositionSearchBar()
    End Sub

    Private Sub EnsureViewQrColumn()
        If DataGridView1 Is Nothing Then Return
        If Not DataGridView1.Columns.Contains("colViewQr") Then
            Dim btnCol As New DataGridViewButtonColumn With {
                .Name = "colViewQr",
                .HeaderText = "QR Code",
                .Text = "View QR",
                .UseColumnTextForButtonValue = True,
                .Width = 80
            }

            If DataGridView1.Columns.Count >= 4 Then
                DataGridView1.Columns.Insert(4, btnCol)
            Else
                DataGridView1.Columns.Add(btnCol)
            End If
        End If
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

    Private Sub CenterWithinParent()
        If Me.Parent Is Nothing Then Return

        Dim x As Integer = Math.Max(0, (Me.Parent.ClientSize.Width - Me.Width) \ 2)
        Dim y As Integer = Math.Max(0, (Me.Parent.ClientSize.Height - Me.Height) \ 2)
        Me.Location = New Point(x, y)
        PositionSearchBar()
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
        If isUpdatingLayout Then Return
        PositionSearchBar()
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

    Private Sub Customer_Manager_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.DoubleBuffered = True
        InitializeSearchBar()
        EnsureViewQrColumn()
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
                            "View QR",
                            "Edit",
                            "Print ID",
                            "Delete"
                        )
                    End While
                End Using
            End Using
        End Using
    End Sub

    Private Sub ShowCustomerQrCode(ByVal cidVal As String, ByVal customerName As String)
        If sqlconn Is Nothing Then
            Connect()
        End If

        Dim qrBytes As Byte() = Nothing
        Dim qrSql As String = "SELECT QRcode FROM Customer_tbl WITH (NOLOCK) WHERE CID = @CID"

        Using localConn As New SqlConnection(sqlconn.ConnectionString)
            Using cmdQr As New SqlCommand(qrSql, localConn)
                cmdQr.CommandTimeout = 60
                cmdQr.Parameters.AddWithValue("@CID", cidVal)
                localConn.Open()

                Dim rawVal As Object = cmdQr.ExecuteScalar()
                If rawVal IsNot Nothing AndAlso Not IsDBNull(rawVal) Then
                    qrBytes = CType(rawVal, Byte())
                End If
            End Using
        End Using

        If qrBytes Is Nothing OrElse qrBytes.Length = 0 Then
            MessageBox.Show($"No registered QR code found for {customerName} (CID: {cidVal}).",
                            "QR Code Not Found", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Dim qrBitmap As Bitmap = Nothing
        Try
            Using ms As New MemoryStream(qrBytes)
                Using tempImg As Image = Image.FromStream(ms)
                    qrBitmap = New Bitmap(tempImg)
                End Using
            End Using

            Using dlg As New Form With {
                .Text = $"Customer QR Code - {customerName}",
                .Size = New Size(340, 410),
                .StartPosition = FormStartPosition.CenterParent,
                .FormBorderStyle = FormBorderStyle.FixedDialog,
                .MaximizeBox = False,
                .MinimizeBox = False,
                .BackColor = Color.White
            }
                Dim lblTitle As New Label With {
                    .Text = customerName,
                    .Font = New Font("Segoe UI", 11.0F, FontStyle.Bold),
                    .Dock = DockStyle.Top,
                    .Height = 32,
                    .TextAlign = ContentAlignment.MiddleCenter
                }

                Dim lblCid As New Label With {
                    .Text = $"Customer ID: {cidVal}",
                    .Font = New Font("Segoe UI", 9.0F, FontStyle.Regular),
                    .ForeColor = Color.DimGray,
                    .Dock = DockStyle.Top,
                    .Height = 22,
                    .TextAlign = ContentAlignment.MiddleCenter
                }

                Dim picQr As New PictureBox With {
                    .Image = qrBitmap,
                    .SizeMode = PictureBoxSizeMode.Zoom,
                    .Dock = DockStyle.Fill,
                    .Padding = New Padding(16)
                }

                Dim btnSave As New Button With {
                    .Text = "Save PNG...",
                    .Dock = DockStyle.Bottom,
                    .Height = 36
                }

                AddHandler btnSave.Click, Sub()
                                              Using sfd As New SaveFileDialog With {
                                                  .Filter = "PNG Image|*.png",
                                                  .FileName = $"QR_{cidVal}.png"
                                              }
                                                  If sfd.ShowDialog(dlg) = DialogResult.OK Then
                                                      qrBitmap.Save(sfd.FileName, Imaging.ImageFormat.Png)
                                                      MessageBox.Show("QR code saved.", "Saved",
                                                                      MessageBoxButtons.OK, MessageBoxIcon.Information)
                                                  End If
                                              End Using
                                          End Sub

                dlg.Controls.Add(picQr)
                dlg.Controls.Add(btnSave)
                dlg.Controls.Add(lblCid)
                dlg.Controls.Add(lblTitle)
                dlg.ShowDialog(Me)
            End Using
        Finally
            If qrBitmap IsNot Nothing Then
                qrBitmap.Dispose()
            End If
        End Try
    End Sub

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick
        If DataGridView1.CurrentRow Is Nothing OrElse e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Return
        Dim i As Integer = DataGridView1.CurrentRow.Index
        Dim cidVal As String = DataGridView1.Item(0, i).Value.ToString()
        Dim customerName As String = DataGridView1.Item(1, i).Value.ToString()

        If e.ColumnIndex = 4 Then
            ShowCustomerQrCode(cidVal, customerName)
        ElseIf e.ColumnIndex = 5 Then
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
                                .cb_ext.Text = reader("Extension").ToString()
                                .TextBox10.Text = reader("ContactNumber").ToString()

                                If Not IsDBNull(reader("QRcode")) Then
                                    Dim qr() As Byte = CType(reader("QRcode"), Byte())
                                    Using ms As New MemoryStream(qr)
                                        Using tempImg As Image = Image.FromStream(ms)
                                            If .PictureBox1.Image IsNot Nothing Then
                                                .PictureBox1.Image.Dispose()
                                            End If
                                            .PictureBox1.Image = New Bitmap(tempImg)
                                        End Using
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
        ElseIf e.ColumnIndex = 6 Then
            PrintID.ShowDialog()
        End If
    End Sub

    Private Sub GroupBox1_Enter(sender As Object, e As EventArgs)

    End Sub
End Class