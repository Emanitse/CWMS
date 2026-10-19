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
    End Sub

    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        packagesoption()
    End Sub


    Sub packagesoption()
        Panel1.Controls.Clear()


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
        AddHandler addpackage.Click, AddressOf addpackage_Click
        Panel1.Controls.Add(addpackage)
    End Sub
    Private Sub addpackage_Click(sender As Object, e As EventArgs)
        Packages_Add.AutoNumber()
        'Packages_Add.addbuttons()
        Packages_Add.ShowDialog()
    End Sub
End Class