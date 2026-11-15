Imports System.Data.SqlClient

Public Class ServiceManagement
    Private Sub Button3_Click(sender As Object, e As EventArgs) Handles Button3.Click
        Categorymanager.ShowDialog()
    End Sub

    Private Sub ServiceManagement_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        serviceoption()
        readservices()
    End Sub
    Sub serviceoption()
        Panel1.Controls.Clear()

        Dim addservice As New Button()
        Dim lbl1, lbl2, lbl3 As New Label
        Dim cb1, cb2 As New ComboBox
        addservice.Text = "Add Service"
        addservice.Name = "btn_addservice"
        addservice.Size = New Size(197, 23)
        addservice.Location = New Point(810, 3)
        addservice.BackColor = Color.RoyalBlue
        addservice.ForeColor = Color.White
        addservice.FlatStyle = FlatStyle.Flat


        ' Link the Save button to its click event


        Dim datagridservice As New DataGridView()
        datagridservice.AllowUserToAddRows = False
        datagridservice.AllowUserToDeleteRows = False
        datagridservice.Name = "dgservice"

        Dim btnedit As New DataGridViewButtonColumn
        btnedit.Name = "Column9"
        btnedit.HeaderText = "Edit"
        btnedit.UseColumnTextForButtonValue = True
        btnedit.Width = 75
        btnedit.Text = "Edit"

        Dim btndelte As New DataGridViewButtonColumn
        btndelte.Name = "Column10"
        btndelte.HeaderText = "Delete"
        btndelte.UseColumnTextForButtonValue = True
        btndelte.Width = 75
        btndelte.Text = "Delete"
        datagridservice.Size = New Size(995, 448)
        datagridservice.Location = New Point(3, 43)
        datagridservice.Columns.Add("Column1", "Service ID")
        datagridservice.Columns.Add("Column2", "Category")
        datagridservice.Columns.Add("Column3", "Service")
        datagridservice.Columns.Add("Column4", "Vehicle Type")
        datagridservice.Columns.Add("Column5", "Small")
        datagridservice.Columns.Add("Column6", "Medium")
        datagridservice.Columns.Add("Column7", "large")
        datagridservice.Columns.Add("Column8", "Extra Large")
        datagridservice.Columns.Add(btnedit)
        datagridservice.Columns.Add(btndelte)
        With lbl1
            .Name = "lblfilter"
            .Text = "Filter by:"
            .Location = New Point(24, 12)
            .Size = New Size(43, 13)
        End With
        With lbl2
            .Name = "lblcategory"
            .Text = "Category:"
            .Location = New Point(78, 12)
            .Size = New Size(52, 13)
        End With
        With lbl3
            .Name = "lblvehicletype"
            .Text = "Type:"
            .Location = New Point(279, 12)
            .Size = New Size(34, 13)
        End With
        With cb1
            .Name = "cbcategory"
            .Location = New Point(136, 4)
            .DropDownStyle = ComboBoxStyle.DropDownList
            .Size = New Size(121, 21)
            .Items.Clear()

            str = "SELECT * FROM Category_tbl order by CAT ASC"
            cmd = New SqlCommand(str, sqlconn)
            dr = cmd.ExecuteReader
            While dr.Read
                .Items.Add(dr("Category"))
            End While
            dr.Close()
            cmd.Dispose()
            .Items.Add("All")
        End With
        With cb2
            .Name = "cbtype"
            .Location = New Point(320, 4)
            .DropDownStyle = ComboBoxStyle.DropDownList
            .Size = New Size(121, 21)
            .Items.Clear()
            .Items.Add("All")
            .Items.Add("2 Wheels")
            .Items.Add("4 Wheels")
        End With
        AddHandler addservice.Click, AddressOf addservice_Click
        AddHandler datagridservice.CellClick, AddressOf datagridservice_CellClick
        AddHandler cb1.SelectedIndexChanged, AddressOf cb1_SelectedIndexChanged
        AddHandler cb2.SelectedIndexChanged, AddressOf cb2_SelectedIndexChanged
        Panel1.Controls.Add(addservice)
        Panel1.Controls.Add(datagridservice)
        Panel1.Controls.Add(lbl1)
        Panel1.Controls.Add(lbl2)
        Panel1.Controls.Add(lbl3)
        Panel1.Controls.Add(cb1)
        Panel1.Controls.Add(cb2)

    End Sub
    Private Sub cb1_SelectedIndexChanged()
        Dim cb2 As ComboBox = CType(Panel1.Controls.Find("cbtype", True).FirstOrDefault(), ComboBox)
        Dim cb1 As ComboBox = CType(Panel1.Controls.Find("cbcategory", True).FirstOrDefault(), ComboBox)
        If cb2 IsNot Nothing Then
            cb2.SelectedItem = Nothing
        End If
        If cb1.Text = "All" Then
            str = "Select * from Service_tbl as S inner join Category_tbl as C on S.CAT = C.CAT"
        Else
            str = "Select * from Service_tbl as S inner join Category_tbl as C on S.CAT = C.CAT where Category = '" & cb1.Text & "'"
        End If

        Dim dgrid As DataGridView = CType(Panel1.Controls.Find("dgservice", True).FirstOrDefault(), DataGridView)
        dgrid.Rows.Clear()

        cmd = New SqlClient.SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader
        While dr.Read
            dgrid.Rows.Add(dr("SVC"), dr("Category"), dr("Servicename"), dr("v_type"), dr("v_small"), dr("v_medium"), dr("v_large"),
                           dr("v_xtrlrg"))
        End While
        dr.Close()
        cmd.Dispose()

    End Sub

    Private Sub cb2_SelectedIndexChanged()
        Dim cb2 As ComboBox = CType(Panel1.Controls.Find("cbtype", True).FirstOrDefault(), ComboBox)
        Dim cb1 As ComboBox = CType(Panel1.Controls.Find("cbcategory", True).FirstOrDefault(), ComboBox)
        If cb1 IsNot Nothing Then
            cb1.SelectedItem = Nothing
        End If
        If cb2.Text = "All" Then
            str = "Select * from Service_tbl as S inner join Category_tbl as C on S.CAT = C.CAT"
        Else
            str = "Select * from Service_tbl as S inner join Category_tbl as C on S.CAT = C.CAT where S.v_type = '" & cb2.Text & "'"
        End If
        Dim dgrid As DataGridView = CType(Panel1.Controls.Find("dgservice", True).FirstOrDefault(), DataGridView)
        dgrid.Rows.Clear()

        cmd = New SqlClient.SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader
        While dr.Read
            dgrid.Rows.Add(dr("SVC"), dr("Category"), dr("Servicename"), dr("v_type"), dr("v_small"), dr("v_medium"), dr("v_large"),
                           dr("v_xtrlrg"))
        End While
        dr.Close()
        cmd.Dispose()
    End Sub
    Private Sub datagridservice_CellClick(Sender As Object, e As DataGridViewCellEventArgs)
        Dim dgrid As DataGridView = CType(Panel1.Controls.Find("dgservice", True).FirstOrDefault(), DataGridView)
        If e.ColumnIndex = 8 Then
            Dim i As Integer = dgrid.CurrentRow.Index

            With Service_Add
                .TextBox1.Text = dgrid.Item(0, i).Value.ToString()
                .ComboBox2.Text = dgrid.Item(3, i).Value.ToString()
                .TextBox2.Text = dgrid.Item(2, i).Value.ToString()
                .ComboBox1.Text = dgrid.Item(1, i).Value.ToString()


                Dim txtsmall As TextBox = CType(Service_Add.Panel1.Controls.Find("txt_small", True).FirstOrDefault(), TextBox)
                Dim txtmedium As TextBox = CType(Service_Add.Panel1.Controls.Find("txt_medium", True).FirstOrDefault(), TextBox)
                Dim txtlarge As TextBox = CType(Service_Add.Panel1.Controls.Find("txt_large", True).FirstOrDefault(), TextBox)
                Dim txtextra As TextBox = CType(Service_Add.Panel1.Controls.Find("txt_Extra", True).FirstOrDefault(), TextBox)


                str = "Select * from Service_tbl as S inner join Category_tbl as C on S.CAT = C.CAT where SVC = '" & .TextBox1.Text & "'"
                cmd = New SqlCommand(str, sqlconn)
                dr = cmd.ExecuteReader
                While dr.Read()
                    If txtsmall IsNot Nothing Then
                        txtsmall.Text = dr("v_small").ToString()
                    Else
                    End If
                    If txtmedium IsNot Nothing Then
                        txtmedium.Text = dr("v_medium").ToString()
                    Else
                    End If
                    If txtlarge IsNot Nothing Then
                        txtlarge.Text = dr("v_large").ToString()
                    Else
                    End If
                    If txtextra IsNot Nothing Then
                        txtextra.Text = dr("v_xtrlrg").ToString()
                    Else
                    End If
                End While
                dr.Close()
                cmd.Dispose()
                .updatebuttons()
                .ShowDialog()

            End With
        ElseIf e.ColumnIndex = 9 Then
            Dim confirm = MsgBox("do you want to delete this record", MsgBoxStyle.YesNo)
            If confirm = MsgBoxResult.Yes Then
                Dim i As Integer = dgrid.CurrentRow.Index
                str = "Delete from Service_tbl where SVC = '" & dgrid.Item(0, i).Value.ToString() & "'"
                cmd = New SqlCommand(str, sqlconn)
                cmd.ExecuteNonQuery()
                cmd.Dispose()
                readservices()
                MsgBox("Record Deleted", MsgBoxStyle.Information)
            End If
        End If
    End Sub


    Sub readservices()


        Dim dgrid As DataGridView = CType(Panel1.Controls.Find("dgservice", True).FirstOrDefault(), DataGridView)
        dgrid.Rows.Clear()
        str = "Select * from Service_tbl as S inner join Category_tbl as C on S.CAT = C.CAT"
        cmd = New SqlClient.SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader
        While dr.Read
            dgrid.Rows.Add(dr("SVC"), dr("Category"), dr("Servicename"), dr("v_type"), dr("v_small"), dr("v_medium"), dr("v_large"),
                           dr("v_xtrlrg"))
        End While
        dr.Close()
        cmd.Dispose()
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


        Dim packagepanel As New FlowLayoutPanel
        Dim addpackage As New Button()
        Dim lbl1, lbl2, lbl3 As New Label
        Dim cb1, cb2 As New ComboBox
        With addpackage
            .Text = "Add Package"
            .Name = "btn_addpackage"
            .Size = New Size(197, 23)
            .Location = New Point(810, 3)
            .BackColor = Color.RoyalBlue
            .ForeColor = Color.White
            .FlatStyle = FlatStyle.Flat
        End With
        With packagepanel
            .Name = "PackagePanel"
            .Size = New Size(1000, 488)
            .Location = New Point(3, 60)
            .BackColor = Color.PowderBlue
            .AutoScroll = True
            .WrapContents = True
            ' --- THE ONE-COLUMN SCROLL FIX ---
            .FlowDirection = FlowDirection.LeftToRight ' Keeps rows ordered normally
            .WrapContents = False            ' FORCES everything into a single, un-wrapped line
            .AutoScroll = True                        ' Enables the vertical scrollbar automatically


        End With
        AddHandler addpackage.Click, AddressOf addpackage_Click
        Panel1.Controls.Add(addpackage)
        Panel1.Controls.Add(packagepanel)
        readpackages()
    End Sub

    Sub readpackages()
        Dim packagepanel As FlowLayoutPanel = CType(Panel1.Controls.Find("PackagePanel", True).FirstOrDefault(), FlowLayoutPanel)
        If packagepanel IsNot Nothing Then
            packagepanel.Controls.Clear()
        Else
            MessageBox.Show("FlowLayoutPanel 'PackagePanel' could not be found.")
            Exit Sub
        End If

        str = "SELECT p.PCK, p.Package, p.v_small, p.v_medium, p.v_large, p.v_extra, s.Servicename " &
          "FROM Packages_tbl p " &
          "LEFT JOIN servicepackage sp ON p.PCK = sp.PCK " &
          "LEFT JOIN service_tbl s ON sp.SVC = s.SVC " &
          "ORDER BY p.PCK"

        cmd = New SqlClient.SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader()

        Dim currentPckID As String = ""
        Dim itemPanel As Panel = Nothing
        Dim labelTopY As Integer = 160

        While dr.Read()
            Dim pckId As String = dr("PCK").ToString()
            Dim packageName As String = dr("Package").ToString()
            Dim serviceName As String = If(dr("Servicename") Is DBNull.Value, "No Services", dr("Servicename").ToString())

            If pckId <> currentPckID Then
                currentPckID = pckId
                labelTopY = 160

                itemPanel = New Panel()
                itemPanel.Size = New Size(206, 380)
                itemPanel.BorderStyle = BorderStyle.FixedSingle
                itemPanel.BackColor = Color.White
                itemPanel.Margin = New Padding(5)


                Dim lblName As New Label()
                lblName.Text = packageName
                lblName.Location = New Point(10, 10)
                lblName.AutoSize = True
                lblName.Font = New Font("Segoe UI", 11, FontStyle.Bold)

                Dim lblId As New Label()
                lblId.Text = "ID: " & pckId
                lblId.Location = New Point(10, 32)
                lblId.AutoSize = True
                lblId.ForeColor = Color.Gray
                lblId.Font = New Font("Segoe UI", 8.5, FontStyle.Regular)

                Dim priceSmall As String = If(dr("v_small") Is DBNull.Value, "N/A", Convert.ToDecimal(dr("v_small")).ToString("N2"))
                Dim priceMedium As String = If(dr("v_medium") Is DBNull.Value, "N/A", Convert.ToDecimal(dr("v_medium")).ToString("N2"))
                Dim priceLarge As String = If(dr("v_large") Is DBNull.Value, "N/A", Convert.ToDecimal(dr("v_large")).ToString("N2"))
                Dim priceExtra As String = If(dr("v_extra") Is DBNull.Value, "N/A", Convert.ToDecimal(dr("v_extra")).ToString("N2"))

                Dim lblPrices As New Label()
                lblPrices.Text = $"Small: {priceSmall}" & vbCrLf &
                             $"Medium: {priceMedium}" & vbCrLf &
                             $"Large: {priceLarge}" & vbCrLf &
                             $"Extra: {priceExtra}"
                lblPrices.Location = New Point(12, 55)
                lblPrices.Size = New Size(180, 75)
                lblPrices.Font = New Font("Consolas", 9, FontStyle.Regular)
                lblPrices.ForeColor = Color.DarkSlateGray
                lblPrices.BackColor = Color.FromArgb(245, 247, 250)
                lblPrices.Padding = New Padding(5)

                Dim lblLine As New Label()
                lblLine.Text = "────────────────────"
                lblLine.Location = New Point(10, 138)
                lblLine.AutoSize = True
                lblLine.ForeColor = Color.LightGray

                ' --- NEW: ACTION BUTTONS BLOCK (Placed at the absolute bottom of the card) ---

                ' Configure the Edit Button
                Dim btnEdit As New Button()
                btnEdit.Text = "Edit"
                btnEdit.Size = New Size(85, 30)
                btnEdit.Location = New Point(12, 338) ' Fixed positioning near the card floor
                btnEdit.FlatStyle = FlatStyle.Flat
                btnEdit.BackColor = Color.FromArgb(0, 122, 204) ' Slate Blue
                btnEdit.ForeColor = Color.White
                btnEdit.Font = New Font("Segoe UI", 9, FontStyle.Bold)
                btnEdit.Tag = pckId.ToString ' Store the unique ID here
                AddHandler btnEdit.Click, AddressOf btnPackageEdit_Click

                ' Configure the Delete Button
                Dim btnDelete As New Button()
                btnDelete.Text = "Delete"
                btnDelete.Size = New Size(85, 30)
                btnDelete.Location = New Point(107, 338) ' Positioned side-by-side with Edit
                btnDelete.FlatStyle = FlatStyle.Flat
                btnDelete.BackColor = Color.FromArgb(209, 52, 56) ' Crimson Red
                btnDelete.ForeColor = Color.White
                btnDelete.Font = New Font("Segoe UI", 9, FontStyle.Bold)
                btnDelete.Tag = pckId ' Store the unique ID here
                AddHandler btnDelete.Click, AddressOf btnPackageDelete_Click

                ' Add structural elements and the action controls to the panel card
                itemPanel.Controls.Add(lblName)
                itemPanel.Controls.Add(lblId)
                itemPanel.Controls.Add(lblPrices)
                itemPanel.Controls.Add(lblLine)
                itemPanel.Controls.Add(btnEdit)
                itemPanel.Controls.Add(btnDelete)

                packagepanel.Controls.Add(itemPanel)
            End If

            ' Append the related service strings between the divider line and action buttons
            If itemPanel IsNot Nothing AndAlso dr("Servicename") IsNot DBNull.Value Then
                Dim lblService As New Label()
                lblService.Text = "• " & serviceName
                lblService.Location = New Point(12, labelTopY)
                lblService.AutoSize = False
                lblService.Width = 182
                ' Caps height at 30 pixels so a massive services list won't bleed down over our buttons
                lblService.Height = 30
                lblService.Font = New Font("Segoe UI", 8.5, FontStyle.Regular)
                lblService.ForeColor = Color.FromArgb(64, 64, 64)

                itemPanel.Controls.Add(lblService)

                labelTopY += 32
            End If
        End While

        dr.Close()
        cmd.Dispose()
    End Sub
    Private Sub btnPackageDelete_Click(sender As Object, e As EventArgs)
        Dim confirm = MsgBox("Do you want to delete this package?", MsgBoxStyle.YesNo + MsgBoxStyle.Question, "Confirm Delete")
        If confirm = MsgBoxResult.Yes Then
            Dim btn As Button = CType(sender, Button)
            Dim packageId As String = btn.Tag.ToString()
            str = "DELETE FROM packages_tbl WHERE PCK = @PCK"
            cmd = New SqlCommand(str, sqlconn)
            cmd.Parameters.AddWithValue("@PCK", packageId)
            cmd.ExecuteNonQuery()
            cmd.Dispose()
            str = "DELETE FROM ServicePackage WHERE PCK = @PCK"
            cmd = New SqlCommand(str, sqlconn)
            cmd.Parameters.AddWithValue("@PCK", packageId)
            cmd.ExecuteNonQuery()
            cmd.Dispose()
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

        str = "Select * from packages_tbl where PCK = '" & packageId & "'"
        cmd = New SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader()
        While dr.Read
            Packages_Add.TextBox2.Text = dr("Package").ToString()
            Packages_Add.ComboBox2.Text = dr("v_type").ToString()

        End While
        dr.Close()
        cmd.Dispose()


        loadpackageinclude(packageId)
        loadprices(packageId)
        Packages_Add.StartPosition = FormStartPosition.Manual
        Packages_Add.Location = New Point(300, 200)
        Packages_Add.updatebuttons()
        Packages_Add.ShowDialog()
    End Sub

    Sub loadpackageinclude(ByVal pckid As String)
        Packages_Add.DataGridView1.Rows.Clear()
        str = "Select * from ServicePackage as A Inner Join Service_tbl as B on A.SVC = B.SVC where A.PCK = '" & pckid.ToString & "'"
        cmd = New SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader()
        While dr.Read
            Packages_Add.DataGridView1.Rows.Add(dr("SVC"), dr("Servicename"), dr("v_type"), "Remove")
        End While
        dr.Close()
        cmd.Dispose()
        Packages_Add.Label7.Text = Packages_Add.DataGridView1.Rows.Count
    End Sub
    Sub loadprices(ByVal packageid)
        Dim smalltext As TextBox = CType(Packages_Add.Panel1.Controls.Find("txt_small", True).FirstOrDefault(), TextBox)
        Dim mediumtext As TextBox = CType(Packages_Add.Panel1.Controls.Find("txt_medium", True).FirstOrDefault(), TextBox)
        Dim largetext As TextBox = CType(Packages_Add.Panel1.Controls.Find("txt_large", True).FirstOrDefault(), TextBox)
        Dim extratext As TextBox = CType(Packages_Add.Panel1.Controls.Find("txt_Extra", True).FirstOrDefault(), TextBox)

        str = "Select * from packages_tbl where PCK = '" & packageid & "'"
        cmd = New SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader()
        While dr.Read
            If smalltext IsNot Nothing Then
                smalltext.Text = dr("v_small").ToString()
            End If
            If mediumtext IsNot Nothing Then
                mediumtext.Text = dr("v_medium").ToString()
            End If

            If largetext IsNot Nothing Then
                largetext.Text = dr("v_large").ToString()
            End If

            If extratext IsNot Nothing Then
                extratext.Text = dr("v_extra").ToString()
            End If

        End While
        dr.Close()
        cmd.Dispose()

    End Sub

End Class