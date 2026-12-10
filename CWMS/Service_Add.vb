Imports System.Data.Sql
Imports System.Data.SqlClient
Imports System.Linq
Imports System.Windows.Interop

Public Class Service_Add
    Dim CAT As String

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

    Private Sub EnsureServiceAddConnectionOpen()
        If sqlconn Is Nothing Then
            Connect()
        ElseIf sqlconn.State = ConnectionState.Closed Then
            sqlconn.Open()
        End If
    End Sub

    Private Sub Service_Add_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        EnsureServiceAddConnectionOpen()
        TextBox2.MaxLength = 150
        Me.BackColor = Color.PowderBlue
        CenterWithinPanel1()
        RefreshCategoryList(preserveSelection:=True)
    End Sub

    Private Sub Service_Add_Activated(sender As Object, e As EventArgs) Handles Me.Activated
        If Not Me.IsDisposed AndAlso Me.Visible Then
            RefreshCategoryList(preserveSelection:=True)
        End If
    End Sub

    Private Sub Service_Add_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        CenterWithinPanel1()
    End Sub

    Private Sub Service_Add_Resize(sender As Object, e As EventArgs) Handles Me.Resize
        CenterWithinPanel1()
    End Sub

    Sub addbuttons()
        Panel2.Controls.Clear()

        Dim btnsave As New Button With {
            .Text = "Add Service",
            .Name = "btn_addservice",
            .Size = New Size(177, 26),
            .Location = New Point(3, 21),
            .BackColor = Color.RoyalBlue,
            .ForeColor = Color.White,
            .FlatStyle = FlatStyle.Flat
        }

        Dim btncncl As New Button With {
            .Text = "Cancel",
            .Name = "btn_cancel",
            .Size = New Size(177, 26),
            .Location = New Point(214, 21),
            .BackColor = Color.Red,
            .ForeColor = Color.Black,
            .FlatStyle = FlatStyle.Flat
        }

        Panel2.Controls.Add(btnsave)
        Panel2.Controls.Add(btncncl)

        AddHandler btnsave.Click, AddressOf save_btn_click
        AddHandler btncncl.Click, AddressOf exit_btn_click
    End Sub

    Sub load2wopt()
        Panel1.Controls.Clear()

        Dim lbl1 As New Label With {
            .Name = "lbl_small",
            .Text = "Small",
            .Location = New Point(17, 23)
        }

        Dim smalltxt As New TextBox With {
            .Name = "txt_small",
            .TextAlign = HorizontalAlignment.Right,
            .Location = New Point(149, 20),
            .Size = New Size(194, 20)
        }

        Dim lbl2 As New Label With {
            .Name = "lbl_large",
            .Text = "Large",
            .Location = New Point(17, 49)
        }

        Dim lrgtxt As New TextBox With {
            .Name = "txt_large",
            .TextAlign = HorizontalAlignment.Right,
            .Location = New Point(149, 46),
            .Size = New Size(194, 20)
        }

        Panel1.Controls.Add(lbl1)
        Panel1.Controls.Add(smalltxt)
        Panel1.Controls.Add(lbl2)
        Panel1.Controls.Add(lrgtxt)

        AddHandler smalltxt.Leave, AddressOf TextBox_DecimalFormat
        AddHandler lrgtxt.Leave, AddressOf TextBox_DecimalFormat
    End Sub

    Sub load4woptn()
        Panel1.Controls.Clear()

        Dim lbl1 As New Label With {
            .Name = "lbl_small",
            .Text = "Small",
            .Location = New Point(17, 23)
        }

        Dim smalltxt As New TextBox With {
            .Name = "txt_small",
            .TextAlign = HorizontalAlignment.Right,
            .Location = New Point(149, 20),
            .Size = New Size(194, 20)
        }

        Dim lbl2 As New Label With {
            .Name = "lbl_mdm",
            .Text = "Medium",
            .Location = New Point(17, 49)
        }

        Dim mdmtxt As New TextBox With {
            .Name = "txt_medium",
            .TextAlign = HorizontalAlignment.Right,
            .Location = New Point(149, 46),
            .Size = New Size(194, 20)
        }

        Dim lbl3 As New Label With {
            .Name = "lbl_large",
            .Text = "Large",
            .Location = New Point(17, 75)
        }

        Dim lrgtxt As New TextBox With {
            .Name = "txt_large",
            .TextAlign = HorizontalAlignment.Right,
            .Location = New Point(149, 72),
            .Size = New Size(194, 20)
        }

        Dim lbl4 As New Label With {
            .Name = "lbl_extra",
            .Text = "Extra Large",
            .Location = New Point(17, 101)
        }

        Dim xtrlrg As New TextBox With {
            .Name = "txt_Extra",
            .TextAlign = HorizontalAlignment.Right,
            .Location = New Point(149, 98),
            .Size = New Size(194, 20)
        }

        Panel1.Controls.Add(lbl1)
        Panel1.Controls.Add(smalltxt)
        Panel1.Controls.Add(lbl2)
        Panel1.Controls.Add(mdmtxt)
        Panel1.Controls.Add(lbl3)
        Panel1.Controls.Add(lrgtxt)
        Panel1.Controls.Add(lbl4)
        Panel1.Controls.Add(xtrlrg)

        AddHandler smalltxt.Leave, AddressOf TextBox_DecimalFormat
        AddHandler mdmtxt.Leave, AddressOf TextBox_DecimalFormat
        AddHandler lrgtxt.Leave, AddressOf TextBox_DecimalFormat
        AddHandler xtrlrg.Leave, AddressOf TextBox_DecimalFormat
    End Sub

    Private Sub TextBox_DecimalFormat(sender As Object, e As EventArgs)
        Dim currentTextBox As TextBox = CType(sender, TextBox)
        Dim val1 As Decimal

        If Decimal.TryParse(currentTextBox.Text, val1) Then
            currentTextBox.Text = val1.ToString("F2")
        Else
            currentTextBox.Text = "0.00"
        End If
    End Sub

    Private Sub exit_btn_click()
        Me.Close()
    End Sub

    Sub RefreshCategoryList(Optional preserveSelection As Boolean = True)
        EnsureServiceAddConnectionOpen()

        Dim previousCategory As String = If(preserveSelection, ComboBox1.Text.Trim(), String.Empty)
        Dim vType As String = ComboBox2.Text.Trim()

        ComboBox1.BeginUpdate()
        Try
            ComboBox1.Items.Clear()

            Dim sql As String
            If Not String.IsNullOrWhiteSpace(vType) Then
                sql = "SELECT DISTINCT Category FROM Category_tbl WHERE v_type = @v_type ORDER BY Category ASC"
            Else
                sql = "SELECT DISTINCT Category FROM Category_tbl ORDER BY Category ASC"
            End If

            Using cmdLocal As New SqlCommand(sql, sqlconn)
                If Not String.IsNullOrWhiteSpace(vType) Then
                    cmdLocal.Parameters.Add("@v_type", SqlDbType.VarChar, 50).Value = vType
                End If

                Using drLocal As SqlDataReader = cmdLocal.ExecuteReader()
                    While drLocal.Read()
                        If drLocal("Category") IsNot DBNull.Value Then
                            Dim catName As String = drLocal("Category").ToString().Trim()
                            If catName <> "" AndAlso Not ComboBox1.Items.Contains(catName) Then
                                ComboBox1.Items.Add(catName)
                            End If
                        End If
                    End While
                End Using
            End Using

            If Not String.IsNullOrWhiteSpace(previousCategory) Then
                Dim matchIdx As Integer = -1
                For idx As Integer = 0 To ComboBox1.Items.Count - 1
                    If String.Equals(ComboBox1.Items(idx).ToString().Trim(), previousCategory, StringComparison.OrdinalIgnoreCase) Then
                        matchIdx = idx
                        Exit For
                    End If
                Next

                If matchIdx >= 0 Then
                    ComboBox1.SelectedIndex = matchIdx
                Else
                    ComboBox1.SelectedIndex = -1
                    ComboBox1.Text = String.Empty
                    CAT = Nothing
                End If
            Else
                ComboBox1.SelectedIndex = -1
                ComboBox1.Text = String.Empty
                CAT = Nothing
            End If
        Finally
            ComboBox1.EndUpdate()
        End Try

        If Not String.IsNullOrWhiteSpace(ComboBox1.Text) Then
            SyncSelectedCategoryId()
        End If
    End Sub

    Sub loadcategory()
        RefreshCategoryList(preserveSelection:=True)
    End Sub

    Private Sub SyncSelectedCategoryId()
        If String.IsNullOrWhiteSpace(ComboBox1.Text) Then
            CAT = Nothing
            Return
        End If

        EnsureServiceAddConnectionOpen()
        Dim sql As String = "SELECT TOP 1 CAT FROM Category_tbl WHERE Category = @Category"
        If Not String.IsNullOrWhiteSpace(ComboBox2.Text) Then
            sql &= " AND v_type = @v_type"
        End If
        sql &= " ORDER BY CAT ASC"

        Using cmdLocal As New SqlCommand(sql, sqlconn)
            cmdLocal.Parameters.Add("@Category", SqlDbType.VarChar, 100).Value = ComboBox1.Text.Trim()
            If Not String.IsNullOrWhiteSpace(ComboBox2.Text) Then
                cmdLocal.Parameters.Add("@v_type", SqlDbType.VarChar, 50).Value = ComboBox2.Text.Trim()
            End If
            Dim catObj As Object = cmdLocal.ExecuteScalar()
            CAT = If(catObj Is Nothing OrElse IsDBNull(catObj), Nothing, catObj.ToString())
        End Using
    End Sub

    Sub AutoNumber()
        EnsureServiceAddConnectionOpen()

        Dim sql As String = "SELECT MAX(NewNumber) FROM Autonumber WHERE pfx = @pfx"
        Using cmdLocal As New SqlCommand(sql, sqlconn)
            cmdLocal.Parameters.Add("@pfx", SqlDbType.VarChar, 20).Value = "SRN"
            Dim currentNum As Object = cmdLocal.ExecuteScalar()

            If currentNum Is Nothing OrElse IsDBNull(currentNum) OrElse String.IsNullOrWhiteSpace(currentNum.ToString()) Then
                CreateNewAutoNumber()
                Using cmdInit As New SqlCommand(sql, sqlconn)
                    cmdInit.Parameters.Add("@pfx", SqlDbType.VarChar, 20).Value = "SRN"
                    Dim initNum As Object = cmdInit.ExecuteScalar()
                    TextBox1.Text = If(initNum Is Nothing OrElse IsDBNull(initNum), String.Empty, initNum.ToString())
                End Using
            Else
                TextBox1.Text = currentNum.ToString()
            End If
        End Using
    End Sub

    Sub CreateNewAutoNumber()
        Try
            EnsureServiceAddConnectionOpen()
            Using cmdLocal As New SqlCommand("SP_AutoNumber", sqlconn)
                cmdLocal.CommandType = CommandType.StoredProcedure
                cmdLocal.Parameters.Add("@pfx", SqlDbType.VarChar, 20).Value = "SRN"
                cmdLocal.ExecuteNonQuery()
            End Using
        Catch ex As Exception
            MsgBox(ex.Message, MsgBoxStyle.Critical, "AutoNumber Error")
        End Try
    End Sub

    Private Sub ComboBox2_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ComboBox2.SelectedIndexChanged
        If ComboBox2.SelectedIndex = 0 Then
            load2wopt()
            RefreshCategoryList(preserveSelection:=True)
        ElseIf ComboBox2.SelectedIndex >= 1 Then
            load4woptn()
            RefreshCategoryList(preserveSelection:=True)
        End If
    End Sub

    Private Function ParsePriceOrZero(tb As TextBox) As Decimal
        If tb Is Nothing Then Return 0D
        Dim val As Decimal
        If Decimal.TryParse(tb.Text.Trim(), val) Then
            Return val
        End If
        Return 0D
    End Function

    Sub saveservice()
        EnsureServiceAddConnectionOpen()

        Dim txtsmall As TextBox = CType(Panel1.Controls.Find("txt_small", True).FirstOrDefault(), TextBox)
        Dim txtmedium As TextBox = CType(Panel1.Controls.Find("txt_medium", True).FirstOrDefault(), TextBox)
        Dim txtlarge As TextBox = CType(Panel1.Controls.Find("txt_large", True).FirstOrDefault(), TextBox)
        Dim txtextra As TextBox = CType(Panel1.Controls.Find("txt_Extra", True).FirstOrDefault(), TextBox)

        Dim insertSql As String = "INSERT INTO Service_tbl (SVC, CAT, Servicename, v_type, v_small, v_medium, v_large, v_xtrlrg, user_stamp, date_stamp) " &
                                "VALUES (@SVC, @CAT, @Servicename, @v_type, @v_small, @v_medium, @v_large, @v_xtrlrg, @user_stamp, @date_stamp)"

        Using cmdLocal As New SqlCommand(insertSql, sqlconn)
            cmdLocal.Parameters.Add("@SVC", SqlDbType.VarChar, 50).Value = TextBox1.Text.Trim()
            cmdLocal.Parameters.Add("@CAT", SqlDbType.VarChar, 50).Value = CAT
            cmdLocal.Parameters.Add("@Servicename", SqlDbType.VarChar, 150).Value = TextBox2.Text.Trim()
            cmdLocal.Parameters.Add("@v_type", SqlDbType.VarChar, 50).Value = ComboBox2.Text.Trim()

            If ComboBox2.SelectedIndex = 0 Then
                cmdLocal.Parameters.Add("@v_small", SqlDbType.Decimal).Value = ParsePriceOrZero(txtsmall)
                cmdLocal.Parameters.Add("@v_medium", SqlDbType.Decimal).Value = 0D
                cmdLocal.Parameters.Add("@v_large", SqlDbType.Decimal).Value = ParsePriceOrZero(txtlarge)
                cmdLocal.Parameters.Add("@v_xtrlrg", SqlDbType.Decimal).Value = 0D
            Else
                cmdLocal.Parameters.Add("@v_small", SqlDbType.Decimal).Value = ParsePriceOrZero(txtsmall)
                cmdLocal.Parameters.Add("@v_medium", SqlDbType.Decimal).Value = ParsePriceOrZero(txtmedium)
                cmdLocal.Parameters.Add("@v_large", SqlDbType.Decimal).Value = ParsePriceOrZero(txtlarge)
                cmdLocal.Parameters.Add("@v_xtrlrg", SqlDbType.Decimal).Value = ParsePriceOrZero(txtextra)
            End If

            cmdLocal.Parameters.Add("@user_stamp", SqlDbType.VarChar, 100).Value = If(String.IsNullOrWhiteSpace(Fname), "System", Fname)
            cmdLocal.Parameters.Add("@date_stamp", SqlDbType.DateTime).Value = DateTime.Now
            cmdLocal.ExecuteNonQuery()
        End Using
    End Sub

    Private Sub save_btn_click()
        Dim svcCode As String = TextBox1.Text.Trim()
        Dim svcName As String = TextBox2.Text.Trim()
        Dim catName As String = ComboBox1.Text.Trim()
        Dim vType As String = ComboBox2.Text.Trim()

        If String.IsNullOrWhiteSpace(vType) Then
            MsgBox("Please select a vehicle type.", MsgBoxStyle.Critical)
            Return
        End If

        If String.IsNullOrWhiteSpace(catName) OrElse String.IsNullOrWhiteSpace(CAT) Then
            MsgBox("Please select a category.", MsgBoxStyle.Critical)
            Return
        End If

        If String.IsNullOrWhiteSpace(svcName) Then
            MsgBox("Invalid service name.", MsgBoxStyle.Critical)
            Return
        End If

        EnsureServiceAddConnectionOpen()

        Dim existingSVC As Boolean = False
        Dim existingName As Boolean = False

        Dim checkSql As String = "SELECT SVC, CAT, Servicename, v_type FROM Service_tbl"
        Using cmdCheck As New SqlCommand(checkSql, sqlconn)
            Using drCheck As SqlDataReader = cmdCheck.ExecuteReader()
                While drCheck.Read()
                    If String.Equals(drCheck("SVC").ToString().Trim(), svcCode, StringComparison.OrdinalIgnoreCase) Then
                        existingSVC = True
                    ElseIf String.Equals(drCheck("CAT").ToString().Trim(), CAT, StringComparison.OrdinalIgnoreCase) AndAlso
                           String.Equals(drCheck("Servicename").ToString().Trim(), svcName, StringComparison.OrdinalIgnoreCase) AndAlso
                           String.Equals(drCheck("v_type").ToString().Trim(), vType, StringComparison.OrdinalIgnoreCase) Then
                        existingName = True
                    End If
                End While
            End Using
        End Using

        If existingSVC Then
            MsgBox("Service number (SVC) already exists.", MsgBoxStyle.Critical)
            Return
        End If

        If existingName Then
            MsgBox("Service name already exists for this category and vehicle type.", MsgBoxStyle.Critical)
            Return
        End If

        saveservice()
        CreateNewAutoNumber()
        AutoNumber()
        cleartext()
        ServiceManagement.readservices()
        MsgBox("Service successfully saved.", MsgBoxStyle.Information)
    End Sub

    Sub cleartext()
        TextBox2.Clear()
        CAT = Nothing
        ComboBox1.SelectedIndex = -1
        ComboBox1.Text = String.Empty
        ComboBox2.SelectedIndex = -1
        ComboBox2.Text = String.Empty
        Panel1.Controls.Clear()
    End Sub

    Private Sub ComboBox1_DropDown(sender As Object, e As EventArgs) Handles ComboBox1.DropDown
        RefreshCategoryList(preserveSelection:=True)
    End Sub

    Private Sub ComboBox1_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ComboBox1.SelectedIndexChanged
        SyncSelectedCategoryId()
    End Sub

    Sub updatebuttons()
        Panel2.Controls.Clear()

        Dim btnupdate As New Button With {
            .Text = "Update Service",
            .Name = "btn_updtservice",
            .Size = New Size(177, 26),
            .Location = New Point(3, 21),
            .BackColor = Color.DarkGreen,
            .ForeColor = Color.White,
            .FlatStyle = FlatStyle.Flat
        }

        Dim btncncl As New Button With {
            .Text = "Cancel",
            .Name = "btn_cancel",
            .Size = New Size(177, 26),
            .Location = New Point(214, 21),
            .BackColor = Color.Red,
            .ForeColor = Color.Black,
            .FlatStyle = FlatStyle.Flat
        }

        Panel2.Controls.Add(btnupdate)
        Panel2.Controls.Add(btncncl)

        AddHandler btnupdate.Click, AddressOf update_btn_click
        AddHandler btncncl.Click, AddressOf exit_btn_click
    End Sub

    Private Sub update_btn_click()
        If String.IsNullOrWhiteSpace(TextBox2.Text) Then
            MsgBox("Invalid service name.", MsgBoxStyle.Critical)
            Return
        End If

        If String.IsNullOrWhiteSpace(ComboBox1.Text) OrElse String.IsNullOrWhiteSpace(CAT) Then
            MsgBox("Invalid category.", MsgBoxStyle.Critical)
            Return
        End If

        If String.IsNullOrWhiteSpace(ComboBox2.Text) Then
            MsgBox("Invalid vehicle type.", MsgBoxStyle.Critical)
            Return
        End If

        updateservice()
        addbuttons()
        cleartext()
        AutoNumber()
        ServiceManagement.readservices()
        MsgBox("Service successfully updated.", MsgBoxStyle.Information)
    End Sub

    Sub updateservice()
        EnsureServiceAddConnectionOpen()

        Dim txtsmall As TextBox = CType(Panel1.Controls.Find("txt_small", True).FirstOrDefault(), TextBox)
        Dim txtmedium As TextBox = CType(Panel1.Controls.Find("txt_medium", True).FirstOrDefault(), TextBox)
        Dim txtlarge As TextBox = CType(Panel1.Controls.Find("txt_large", True).FirstOrDefault(), TextBox)
        Dim txtextra As TextBox = CType(Panel1.Controls.Find("txt_Extra", True).FirstOrDefault(), TextBox)

        Dim updateSql As String = "UPDATE Service_tbl SET CAT = @CAT, Servicename = @Servicename, v_type = @v_type, " &
                                "v_small = @v_small, v_medium = @v_medium, v_large = @v_large, v_xtrlrg = @v_xtrlrg " &
                                "WHERE SVC = @SVC"

        Using cmdLocal As New SqlCommand(updateSql, sqlconn)
            cmdLocal.Parameters.Add("@SVC", SqlDbType.VarChar, 50).Value = TextBox1.Text.Trim()
            cmdLocal.Parameters.Add("@CAT", SqlDbType.VarChar, 50).Value = CAT
            cmdLocal.Parameters.Add("@Servicename", SqlDbType.VarChar, 150).Value = TextBox2.Text.Trim()
            cmdLocal.Parameters.Add("@v_type", SqlDbType.VarChar, 50).Value = ComboBox2.Text.Trim()

            If ComboBox2.SelectedIndex = 0 Then
                cmdLocal.Parameters.Add("@v_small", SqlDbType.Decimal).Value = ParsePriceOrZero(txtsmall)
                cmdLocal.Parameters.Add("@v_medium", SqlDbType.Decimal).Value = 0D
                cmdLocal.Parameters.Add("@v_large", SqlDbType.Decimal).Value = ParsePriceOrZero(txtlarge)
                cmdLocal.Parameters.Add("@v_xtrlrg", SqlDbType.Decimal).Value = 0D
            Else
                cmdLocal.Parameters.Add("@v_small", SqlDbType.Decimal).Value = ParsePriceOrZero(txtsmall)
                cmdLocal.Parameters.Add("@v_medium", SqlDbType.Decimal).Value = ParsePriceOrZero(txtmedium)
                cmdLocal.Parameters.Add("@v_large", SqlDbType.Decimal).Value = ParsePriceOrZero(txtlarge)
                cmdLocal.Parameters.Add("@v_xtrlrg", SqlDbType.Decimal).Value = ParsePriceOrZero(txtextra)
            End If

            cmdLocal.ExecuteNonQuery()
        End Using
    End Sub

    Private Sub Panel1_Paint(sender As Object, e As PaintEventArgs) Handles Panel1.Paint

    End Sub
End Class