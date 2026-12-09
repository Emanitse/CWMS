Imports System.Data.SqlClient

Public Class ServiceManagement
    Private WithEvents btnExit As Button
    Private backdropBox As PictureBox
    Private isUpdatingLayout As Boolean = False
    Private isBackdropCaptured As Boolean = False
    Private isFiltering As Boolean = False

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
                .Name = "ServiceManagementBackdropBlur",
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

    Private Sub ServiceManagement_ParentChanged(sender As Object, e As EventArgs) Handles Me.ParentChanged
        If isUpdatingLayout Then Return
        CenterWithinParent()
        If Me.Parent IsNot Nothing Then
            AddHandler Me.Parent.Resize, AddressOf ParentContainer_Resize
            EnsureBackgroundBlur()
        End If
    End Sub

    Private Sub ServiceManagement_Resize(sender As Object, e As EventArgs) Handles Me.Resize
        PositionTopBarControls()
    End Sub

    Private Sub ServiceManagement_VisibleChanged(sender As Object, e As EventArgs) Handles Me.VisibleChanged
        If isUpdatingLayout Then Return
        If Me.Visible AndAlso Me.Parent IsNot Nothing Then
            CenterWithinParent()
            EnsureBackgroundBlur()
        ElseIf Not Me.Visible AndAlso backdropBox IsNot Nothing Then
            backdropBox.Visible = False
        End If
    End Sub

    Private Sub ServiceManagement_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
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

    Private Sub Button3_Click(sender As Object, e As EventArgs) Handles Button3.Click
        Categorymanager.ShowDialog()
    End Sub

    Private Sub ServiceManagement_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.DoubleBuffered = True
        InitializeExitButton()
        CenterWithinParent()
        EnsureBackgroundBlur()

        Connect()
        serviceoption()
        readservices()
    End Sub

    Private Sub EnsureServiceConnectionOpen()
        If sqlconn Is Nothing Then
            Connect()
        ElseIf sqlconn.State = ConnectionState.Closed Then
            sqlconn.Open()
        End If
    End Sub

    Sub serviceoption()
        Panel1.Controls.Clear()

        Dim filterBar As New Panel With {
            .Name = "pnlFilterBar",
            .Location = New Point(3, 2),
            .Size = New Size(995, 36),
            .BackColor = Color.FromArgb(241, 245, 249),
            .BorderStyle = BorderStyle.FixedSingle
        }



        Dim lblCategory As New Label With {
            .Name = "lblcategory",
            .Text = "Category",
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Regular),
            .ForeColor = Color.FromArgb(71, 85, 105),
            .Location = New Point(56, 10),
            .AutoSize = True
        }

        Dim cbCategory As New ComboBox With {
            .Name = "cbcategory",
            .Location = New Point(112, 7),
            .Size = New Size(155, 23),
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Regular),
            .DropDownStyle = ComboBoxStyle.DropDownList
        }

        Dim lblVehicleType As New Label With {
            .Name = "lblvehicletype",
            .Text = "Vehicle Type",
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Regular),
            .ForeColor = Color.FromArgb(71, 85, 105),
            .Location = New Point(278, 10),
            .AutoSize = True
        }

        Dim cbType As New ComboBox With {
            .Name = "cbtype",
            .Location = New Point(352, 7),
            .Size = New Size(125, 23),
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Regular),
            .DropDownStyle = ComboBoxStyle.DropDownList
        }

        Dim lblSearch As New Label With {
            .Name = "lblsearch",
            .Text = "Search",
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Regular),
            .ForeColor = Color.FromArgb(71, 85, 105),
            .Location = New Point(488, 10),
            .AutoSize = True
        }

        Dim txtSearch As New TextBox With {
            .Name = "txtsearchservice",
            .Location = New Point(534, 7),
            .Size = New Size(175, 22),
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Regular)
        }


        Dim addservice As New Button With {
            .Name = "btn_addservice",
            .Text = "+ Add Service",
            .Location = New Point(788, 6),
            .Size = New Size(197, 24),
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold),
            .BackColor = Color.RoyalBlue,
            .ForeColor = Color.White,
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand
        }
        addservice.FlatAppearance.BorderSize = 0

        isFiltering = True
        Try
            EnsureServiceConnectionOpen()

            cbCategory.Items.Clear()
            cbCategory.Items.Add("All")

            Dim catSql As String = "SELECT Category FROM Category_tbl ORDER BY Category ASC"
            Using cmdCat As New SqlCommand(catSql, sqlconn)
                cmdCat.CommandTimeout = 30
                Using drCat As SqlDataReader = cmdCat.ExecuteReader()
                    While drCat.Read()
                        If drCat("Category") IsNot DBNull.Value Then
                            Dim catName As String = drCat("Category").ToString().Trim()
                            If catName <> "" AndAlso Not cbCategory.Items.Contains(catName) Then
                                cbCategory.Items.Add(catName)
                            End If
                        End If
                    End While
                End Using
            End Using
            cbCategory.SelectedIndex = 0

            cbType.Items.Clear()
            cbType.Items.Add("All")
            cbType.Items.Add("2 Wheels")
            cbType.Items.Add("4 Wheels")
            cbType.SelectedIndex = 0
        Finally
            isFiltering = False
        End Try

        Dim datagridservice As New DataGridView With {
            .Name = "dgservice",
            .AllowUserToAddRows = False,
            .AllowUserToDeleteRows = False,
            .ReadOnly = True,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            .MultiSelect = False,
            .RowHeadersVisible = False,
            .BackgroundColor = Color.White,
            .BorderStyle = BorderStyle.FixedSingle,
            .Location = New Point(3, 43),
            .Size = New Size(995, 448)
        }

        Dim btnedit As New DataGridViewButtonColumn With {
            .Name = "Column9",
            .HeaderText = "Edit",
            .UseColumnTextForButtonValue = True,
            .Width = 75,
            .Text = "Edit"
        }

        Dim btndelte As New DataGridViewButtonColumn With {
            .Name = "Column10",
            .HeaderText = "Delete",
            .UseColumnTextForButtonValue = True,
            .Width = 75,
            .Text = "Delete"
        }

        datagridservice.Columns.Add("Column1", "Service ID")
        datagridservice.Columns.Add("Column2", "Category")
        datagridservice.Columns.Add("Column3", "Service")
        datagridservice.Columns("Column3").Width = 142
        datagridservice.Columns.Add("Column4", "Vehicle Type")
        datagridservice.Columns.Add("Column5", "Small")
        datagridservice.Columns.Add("Column6", "Medium")
        datagridservice.Columns.Add("Column7", "Large")
        datagridservice.Columns.Add("Column8", "Extra Large")
        datagridservice.Columns.Add(btnedit)
        datagridservice.Columns.Add(btndelte)

        AddHandler cbCategory.SelectedIndexChanged, AddressOf FilterControls_Changed
        AddHandler cbType.SelectedIndexChanged, AddressOf FilterControls_Changed
        AddHandler txtSearch.TextChanged, AddressOf FilterControls_Changed

        AddHandler addservice.Click, AddressOf addservice_Click
        AddHandler datagridservice.CellClick, AddressOf datagridservice_CellClick

        filterBar.Controls.Add(lblFilterPrefix)
        filterBar.Controls.Add(lblCategory)
        filterBar.Controls.Add(cbCategory)
        filterBar.Controls.Add(lblVehicleType)
        filterBar.Controls.Add(cbType)
        filterBar.Controls.Add(lblSearch)
        filterBar.Controls.Add(txtSearch)
        filterBar.Controls.Add(btnReset)
        filterBar.Controls.Add(addservice)

        Panel1.Controls.Add(filterBar)
        Panel1.Controls.Add(datagridservice)
    End Sub

    Private Sub FilterControls_Changed(sender As Object, e As EventArgs)
        If isFiltering Then Return
        readservices()
    End Sub

    Private Sub btnResetFilter_Click(sender As Object, e As EventArgs)
        Dim cbCategory As ComboBox = CType(Panel1.Controls.Find("cbcategory", True).FirstOrDefault(), ComboBox)
        Dim cbType As ComboBox = CType(Panel1.Controls.Find("cbtype", True).FirstOrDefault(), ComboBox)
        Dim txtSearch As TextBox = CType(Panel1.Controls.Find("txtsearchservice", True).FirstOrDefault(), TextBox)

        isFiltering = True
        Try
            If cbCategory IsNot Nothing AndAlso cbCategory.Items.Count > 0 Then cbCategory.SelectedIndex = 0
            If cbType IsNot Nothing AndAlso cbType.Items.Count > 0 Then cbType.SelectedIndex = 0
            If txtSearch IsNot Nothing Then txtSearch.Clear()
        Finally
            isFiltering = False
        End Try

        readservices()
    End Sub

    Sub readservices()
        Dim dgrid As DataGridView = CType(Panel1.Controls.Find("dgservice", True).FirstOrDefault(), DataGridView)
        If dgrid Is Nothing Then Return

        Dim cbCategory As ComboBox = CType(Panel1.Controls.Find("cbcategory", True).FirstOrDefault(), ComboBox)
        Dim cbType As ComboBox = CType(Panel1.Controls.Find("cbtype", True).FirstOrDefault(), ComboBox)
        Dim txtSearch As TextBox = CType(Panel1.Controls.Find("txtsearchservice", True).FirstOrDefault(), TextBox)

        Dim selectedCategory As String = If(cbCategory IsNot Nothing AndAlso cbCategory.SelectedItem IsNot Nothing, cbCategory.SelectedItem.ToString(), "All")
        Dim selectedType As String = If(cbType IsNot Nothing AndAlso cbType.SelectedItem IsNot Nothing, cbType.SelectedItem.ToString(), "All")
        Dim searchText As String = If(txtSearch IsNot Nothing, txtSearch.Text.Trim(), "")

        dgrid.Rows.Clear()
        EnsureServiceConnectionOpen()

        Dim sql As String = "SELECT S.SVC, C.Category, S.Servicename, S.v_type, S.v_small, S.v_medium, S.v_large, S.v_xtrlrg " &
                          "FROM Service_tbl AS S " &
                          "INNER JOIN Category_tbl AS C ON S.CAT = C.CAT " &
                          "WHERE 1 = 1"

        Using cmdLocal As New SqlCommand()
            cmdLocal.Connection = sqlconn
            cmdLocal.CommandTimeout = 30

            If Not String.Equals(selectedCategory, "All", StringComparison.OrdinalIgnoreCase) AndAlso selectedCategory <> "" Then
                sql &= " AND C.Category = @Category"
                cmdLocal.Parameters.Add("@Category", SqlDbType.VarChar, 100).Value = selectedCategory
            End If

            If Not String.Equals(selectedType, "All", StringComparison.OrdinalIgnoreCase) AndAlso selectedType <> "" Then
                sql &= " AND S.v_type = @VehicleType"
                cmdLocal.Parameters.Add("@VehicleType", SqlDbType.VarChar, 50).Value = selectedType
            End If

            If searchText <> "" Then
                sql &= " AND (S.Servicename LIKE @Search OR S.SVC LIKE @Search)"
                cmdLocal.Parameters.Add("@Search", SqlDbType.VarChar, 150).Value = "%" & searchText & "%"
            End If

            sql &= " ORDER BY S.SVC ASC"
            cmdLocal.CommandText = sql

            Using drLocal As SqlDataReader = cmdLocal.ExecuteReader()
                While drLocal.Read()
                    dgrid.Rows.Add(
                        drLocal("SVC"),
                        drLocal("Category"),
                        drLocal("Servicename"),
                        drLocal("v_type"),
                        drLocal("v_small"),
                        drLocal("v_medium"),
                        drLocal("v_large"),
                        drLocal("v_xtrlrg")
                    )
                End While
            End Using
        End Using
    End Sub

    Private Sub datagridservice_CellClick(sender As Object, e As DataGridViewCellEventArgs)
        If e.RowIndex < 0 Then Return
        Dim dgrid As DataGridView = CType(Panel1.Controls.Find("dgservice", True).FirstOrDefault(), DataGridView)
        If dgrid Is Nothing Then Return

        If e.ColumnIndex = 8 Then
            Dim i As Integer = e.RowIndex

            With Service_Add
                .TextBox1.Text = dgrid.Item(0, i).Value.ToString()
                .ComboBox2.Text = dgrid.Item(3, i).Value.ToString()
                .TextBox2.Text = dgrid.Item(2, i).Value.ToString()
                .ComboBox1.Text = dgrid.Item(1, i).Value.ToString()

                Dim txtsmall As TextBox = CType(Service_Add.Panel1.Controls.Find("txt_small", True).FirstOrDefault(), TextBox)
                Dim txtmedium As TextBox = CType(Service_Add.Panel1.Controls.Find("txt_medium", True).FirstOrDefault(), TextBox)
                Dim txtlarge As TextBox = CType(Service_Add.Panel1.Controls.Find("txt_large", True).FirstOrDefault(), TextBox)
                Dim txtextra As TextBox = CType(Service_Add.Panel1.Controls.Find("txt_Extra", True).FirstOrDefault(), TextBox)

                EnsureServiceConnectionOpen()
                Dim sql As String = "SELECT S.v_small, S.v_medium, S.v_large, S.v_xtrlrg FROM Service_tbl AS S WHERE S.SVC = @SVC"
                Using cmdLocal As New SqlCommand(sql, sqlconn)
                    cmdLocal.Parameters.Add("@SVC", SqlDbType.VarChar, 50).Value = .TextBox1.Text
                    Using drLocal As SqlDataReader = cmdLocal.ExecuteReader()
                        If drLocal.Read() Then
                            If txtsmall IsNot Nothing Then txtsmall.Text = drLocal("v_small").ToString()
                            If txtmedium IsNot Nothing Then txtmedium.Text = drLocal("v_medium").ToString()
                            If txtlarge IsNot Nothing Then txtlarge.Text = drLocal("v_large").ToString()
                            If txtextra IsNot Nothing Then txtextra.Text = drLocal("v_xtrlrg").ToString()
                        End If
                    End Using
                End Using

                .updatebuttons()
                .ShowDialog()
            End With
        ElseIf e.ColumnIndex = 9 Then
            Dim confirm = MsgBox("Do you want to delete this record?", MsgBoxStyle.YesNo + MsgBoxStyle.Question, "Confirm Delete")
            If confirm = MsgBoxResult.Yes Then
                Dim svcId As String = dgrid.Item(0, e.RowIndex).Value.ToString()
                EnsureServiceConnectionOpen()
                Using cmdLocal As New SqlCommand("DELETE FROM Service_tbl WHERE SVC = @SVC", sqlconn)
                    cmdLocal.Parameters.Add("@SVC", SqlDbType.VarChar, 50).Value = svcId
                    cmdLocal.ExecuteNonQuery()
                End Using
                readservices()
                MsgBox("Record Deleted", MsgBoxStyle.Information)
            End If
        End If
    End Sub

    Private Sub addservice_Click(sender As Object, e As EventArgs)
        Service_Add.AutoNumber()
        Service_Add.addbuttons()
        Service_Add.ShowDialog()
    End Sub

    Private Sub Panel1_Paint(sender As Object, e As PaintEventArgs) Handles Panel1.Paint

    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        serviceoption()
        readservices()
    End Sub

    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        packagesoption()
    End Sub

    Sub packagesoption()
        Panel1.Controls.Clear()

        Dim packagepanel As New FlowLayoutPanel With {
            .Name = "PackagePanel",
            .Size = New Size(1000, 488),
            .Location = New Point(3, 60),
            .BackColor = Color.PowderBlue,
            .FlowDirection = FlowDirection.LeftToRight,
            .WrapContents = False,
            .AutoScroll = True
        }

        Dim addpackage As New Button With {
            .Text = "Add Package",
            .Name = "btn_addpackage",
            .Size = New Size(197, 23),
            .Location = New Point(810, 3),
            .BackColor = Color.RoyalBlue,
            .ForeColor = Color.White,
            .FlatStyle = FlatStyle.Flat
        }

        AddHandler addpackage.Click, AddressOf addpackage_Click
        Panel1.Controls.Add(addpackage)
        Panel1.Controls.Add(packagepanel)
        readpackages()
    End Sub

    Sub readpackages()
        Dim packagepanel As FlowLayoutPanel = CType(Panel1.Controls.Find("PackagePanel", True).FirstOrDefault(), FlowLayoutPanel)
        If packagepanel Is Nothing Then
            MessageBox.Show("FlowLayoutPanel 'PackagePanel' could not be found.")
            Exit Sub
        End If
        packagepanel.Controls.Clear()

        EnsureServiceConnectionOpen()
        Dim sql As String = "SELECT p.PCK, p.Package, p.v_small, p.v_medium, p.v_large, p.v_extra, s.Servicename " &
                          "FROM Packages_tbl p " &
                          "LEFT JOIN servicepackage sp ON p.PCK = sp.PCK " &
                          "LEFT JOIN service_tbl s ON sp.SVC = s.SVC " &
                          "ORDER BY p.PCK"

        Using cmdLocal As New SqlCommand(sql, sqlconn)
            Using drLocal As SqlDataReader = cmdLocal.ExecuteReader()
                Dim currentPckID As String = ""
                Dim itemPanel As Panel = Nothing
                Dim labelTopY As Integer = 160

                While drLocal.Read()
                    Dim pckId As String = drLocal("PCK").ToString()
                    Dim packageName As String = drLocal("Package").ToString()
                    Dim serviceName As String = If(drLocal("Servicename") Is DBNull.Value, "No Services", drLocal("Servicename").ToString())

                    If pckId <> currentPckID Then
                        currentPckID = pckId
                        labelTopY = 160

                        itemPanel = New Panel With {
                            .Size = New Size(206, 380),
                            .BorderStyle = BorderStyle.FixedSingle,
                            .BackColor = Color.White,
                            .Margin = New Padding(5)
                        }

                        Dim lblName As New Label With {
                            .Text = packageName,
                            .Location = New Point(10, 10),
                            .AutoSize = True,
                            .Font = New Font("Segoe UI", 11, FontStyle.Bold)
                        }

                        Dim lblId As New Label With {
                            .Text = "ID: " & pckId,
                            .Location = New Point(10, 32),
                            .AutoSize = True,
                            .ForeColor = Color.Gray,
                            .Font = New Font("Segoe UI", 8.5, FontStyle.Regular)
                        }

                        Dim priceSmall As String = If(drLocal("v_small") Is DBNull.Value, "N/A", Convert.ToDecimal(drLocal("v_small")).ToString("N2"))
                        Dim priceMedium As String = If(drLocal("v_medium") Is DBNull.Value, "N/A", Convert.ToDecimal(drLocal("v_medium")).ToString("N2"))
                        Dim priceLarge As String = If(drLocal("v_large") Is DBNull.Value, "N/A", Convert.ToDecimal(drLocal("v_large")).ToString("N2"))
                        Dim priceExtra As String = If(drLocal("v_extra") Is DBNull.Value, "N/A", Convert.ToDecimal(drLocal("v_extra")).ToString("N2"))

                        Dim lblPrices As New Label With {
                            .Text = $"Small: {priceSmall}" & vbCrLf &
                                    $"Medium: {priceMedium}" & vbCrLf &
                                    $"Large: {priceLarge}" & vbCrLf &
                                    $"Extra: {priceExtra}",
                            .Location = New Point(12, 55),
                            .Size = New Size(180, 75),
                            .Font = New Font("Consolas", 9, FontStyle.Regular),
                            .ForeColor = Color.DarkSlateGray,
                            .BackColor = Color.FromArgb(245, 247, 250),
                            .Padding = New Padding(5)
                        }

                        Dim lblLine As New Label With {
                            .Text = "────────────────────",
                            .Location = New Point(10, 138),
                            .AutoSize = True,
                            .ForeColor = Color.LightGray
                        }

                        Dim btnEdit As New Button With {
                            .Text = "Edit",
                            .Size = New Size(85, 30),
                            .Location = New Point(12, 338),
                            .FlatStyle = FlatStyle.Flat,
                            .BackColor = Color.FromArgb(0, 122, 204),
                            .ForeColor = Color.White,
                            .Font = New Font("Segoe UI", 9, FontStyle.Bold),
                            .Tag = pckId
                        }
                        AddHandler btnEdit.Click, AddressOf btnPackageEdit_Click

                        Dim btnDelete As New Button With {
                            .Text = "Delete",
                            .Size = New Size(85, 30),
                            .Location = New Point(107, 338),
                            .FlatStyle = FlatStyle.Flat,
                            .BackColor = Color.FromArgb(209, 52, 56),
                            .ForeColor = Color.White,
                            .Font = New Font("Segoe UI", 9, FontStyle.Bold),
                            .Tag = pckId
                        }
                        AddHandler btnDelete.Click, AddressOf btnPackageDelete_Click

                        itemPanel.Controls.Add(lblName)
                        itemPanel.Controls.Add(lblId)
                        itemPanel.Controls.Add(lblPrices)
                        itemPanel.Controls.Add(lblLine)
                        itemPanel.Controls.Add(btnEdit)
                        itemPanel.Controls.Add(btnDelete)

                        packagepanel.Controls.Add(itemPanel)
                    End If

                    If itemPanel IsNot Nothing AndAlso drLocal("Servicename") IsNot DBNull.Value Then
                        Dim lblService As New Label With {
                            .Text = "• " & serviceName,
                            .Location = New Point(12, labelTopY),
                            .AutoSize = False,
                            .Width = 182,
                            .Height = 30,
                            .Font = New Font("Segoe UI", 8.5, FontStyle.Regular),
                            .ForeColor = Color.FromArgb(64, 64, 64)
                        }

                        itemPanel.Controls.Add(lblService)
                        labelTopY += 32
                    End If
                End While
            End Using
        End Using
    End Sub

    Private Sub btnPackageDelete_Click(sender As Object, e As EventArgs)
        Dim confirm = MsgBox("Do you want to delete this package?", MsgBoxStyle.YesNo + MsgBoxStyle.Question, "Confirm Delete")
        If confirm = MsgBoxResult.Yes Then
            Dim btn As Button = CType(sender, Button)
            Dim packageId As String = btn.Tag.ToString()
            EnsureServiceConnectionOpen()

            Using cmd1 As New SqlCommand("DELETE FROM packages_tbl WHERE PCK = @PCK", sqlconn)
                cmd1.Parameters.Add("@PCK", SqlDbType.VarChar, 50).Value = packageId
                cmd1.ExecuteNonQuery()
            End Using

            Using cmd2 As New SqlCommand("DELETE FROM ServicePackage WHERE PCK = @PCK", sqlconn)
                cmd2.Parameters.Add("@PCK", SqlDbType.VarChar, 50).Value = packageId
                cmd2.ExecuteNonQuery()
            End Using

            MsgBox("Package deleted successfully.", MsgBoxStyle.Information, "Delete Package")
            readpackages()
        End If
    End Sub

    Private Sub addpackage_Click(sender As Object, e As EventArgs)
        Packages_Add.StartPosition = FormStartPosition.Manual
        Packages_Add.Location = New Point(300, 200)
        Packages_Add.AutoNumber()
        Packages_Add.addbuttons()
        Packages_Add.ShowDialog()
    End Sub

    Private Sub btnPackageEdit_Click(sender As Object, e As EventArgs)
        Dim btn As Button = CType(sender, Button)
        Dim packageId As String = btn.Tag.ToString()
        Packages_Add.TextBox1.Text = packageId

        EnsureServiceConnectionOpen()
        Using cmdLocal As New SqlCommand("SELECT Package, v_type FROM packages_tbl WHERE PCK = @PCK", sqlconn)
            cmdLocal.Parameters.Add("@PCK", SqlDbType.VarChar, 50).Value = packageId
            Using drLocal As SqlDataReader = cmdLocal.ExecuteReader()
                If drLocal.Read() Then
                    Packages_Add.TextBox2.Text = drLocal("Package").ToString()
                    Packages_Add.ComboBox2.Text = drLocal("v_type").ToString()
                End If
            End Using
        End Using

        loadpackageinclude(packageId)
        loadprices(packageId)
        Packages_Add.StartPosition = FormStartPosition.Manual
        Packages_Add.Location = New Point(300, 200)
        Packages_Add.updatebuttons()
        Packages_Add.ShowDialog()
    End Sub

    Sub loadpackageinclude(ByVal pckid As String)
        Packages_Add.DataGridView1.Rows.Clear()
        EnsureServiceConnectionOpen()

        Dim sql As String = "SELECT B.SVC, B.Servicename, B.v_type " &
                          "FROM ServicePackage AS A " &
                          "INNER JOIN Service_tbl AS B ON A.SVC = B.SVC " &
                          "WHERE A.PCK = @PCK"
        Using cmdLocal As New SqlCommand(sql, sqlconn)
            cmdLocal.Parameters.Add("@PCK", SqlDbType.VarChar, 50).Value = pckid
            Using drLocal As SqlDataReader = cmdLocal.ExecuteReader()
                While drLocal.Read()
                    Packages_Add.DataGridView1.Rows.Add(drLocal("SVC"), drLocal("Servicename"), drLocal("v_type"), "Remove")
                End While
            End Using
        End Using

        Packages_Add.Label7.Text = Packages_Add.DataGridView1.Rows.Count.ToString()
    End Sub

    Sub loadprices(ByVal packageid As String)
        Dim smalltext As TextBox = CType(Packages_Add.Panel1.Controls.Find("txt_small", True).FirstOrDefault(), TextBox)
        Dim mediumtext As TextBox = CType(Packages_Add.Panel1.Controls.Find("txt_medium", True).FirstOrDefault(), TextBox)
        Dim largetext As TextBox = CType(Packages_Add.Panel1.Controls.Find("txt_large", True).FirstOrDefault(), TextBox)
        Dim extratext As TextBox = CType(Packages_Add.Panel1.Controls.Find("txt_Extra", True).FirstOrDefault(), TextBox)

        EnsureServiceConnectionOpen()
        Using cmdLocal As New SqlCommand("SELECT v_small, v_medium, v_large, v_extra FROM packages_tbl WHERE PCK = @PCK", sqlconn)
            cmdLocal.Parameters.Add("@PCK", SqlDbType.VarChar, 50).Value = packageid
            Using drLocal As SqlDataReader = cmdLocal.ExecuteReader()
                If drLocal.Read() Then
                    If smalltext IsNot Nothing Then smalltext.Text = drLocal("v_small").ToString()
                    If mediumtext IsNot Nothing Then mediumtext.Text = drLocal("v_medium").ToString()
                    If largetext IsNot Nothing Then largetext.Text = drLocal("v_large").ToString()
                    If extratext IsNot Nothing Then extratext.Text = drLocal("v_extra").ToString()
                End If
            End Using
        End Using
    End Sub
End Class