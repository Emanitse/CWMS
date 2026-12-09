Imports System.Data.SqlClient

Public Class Staff_logs
    Private backdropBox As PictureBox
    Private hookedParent As Control
    Private isUpdatingLayout As Boolean = False
    Private isBackdropCaptured As Boolean = False

    Public Shared Function HasActiveProgress(ByVal staffId As String) As Boolean
        If String.IsNullOrWhiteSpace(staffId) Then Return False

        If sqlconn Is Nothing OrElse String.IsNullOrWhiteSpace(sqlconn.ConnectionString) Then
            Connect()
        End If
        If sqlconn.State = ConnectionState.Closed Then
            sqlconn.Open()
        End If

        Dim sql As String = "
            SELECT COUNT(*)
            FROM Service_progress
            WHERE Staffid = @Staffid
              AND Status IN ('On Progress', 'On going', 'Waiting');"

        Using cmdCheck As New SqlCommand(sql, sqlconn)
            cmdCheck.Parameters.Add("@Staffid", SqlDbType.VarChar, 50).Value = staffId.Trim()
            Dim activeCount As Integer = Convert.ToInt32(cmdCheck.ExecuteScalar())
            Return activeCount > 0
        End Using
    End Function

    Public Shared Function CanStaffClockOut(ByVal staffId As String, Optional ByVal showWarning As Boolean = True) As Boolean
        If HasActiveProgress(staffId) Then
            If showWarning Then
                MessageBox.Show(
                    "Staff member (" & staffId.Trim() & ") currently has a service in progress and cannot clock OUT yet. " &
                    "Complete or reassign the active slot job first.",
                    "Time Out Blocked - Service In Progress",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                )
            End If
            Return False
        End If

        Return True
    End Function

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
                .Name = "StaffLogsBackdropBlur",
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
        If hookedParent IsNot Nothing Then
            RemoveHandler hookedParent.Resize, AddressOf ParentContainer_Resize
            hookedParent = Nothing
        End If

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
        If backdropBox IsNot Nothing AndAlso Me.Parent IsNot Nothing Then
            backdropBox.Size = Me.Parent.ClientSize
        End If
    End Sub

    Private Sub Staff_logs_ParentChanged(sender As Object, e As EventArgs) Handles Me.ParentChanged
        If isUpdatingLayout Then Return
        If hookedParent IsNot Nothing Then
            RemoveHandler hookedParent.Resize, AddressOf ParentContainer_Resize
            hookedParent = Nothing
        End If

        CenterWithinParent()
        If Me.Parent IsNot Nothing Then
            hookedParent = Me.Parent
            AddHandler hookedParent.Resize, AddressOf ParentContainer_Resize
            EnsureBackgroundBlur()
        End If
    End Sub

    Private Sub Staff_logs_VisibleChanged(sender As Object, e As EventArgs) Handles Me.VisibleChanged
        If isUpdatingLayout Then Return
        If Me.Visible AndAlso Me.Parent IsNot Nothing Then
            CenterWithinParent()
            EnsureBackgroundBlur()
        ElseIf Not Me.Visible AndAlso backdropBox IsNot Nothing Then
            backdropBox.Visible = False
        End If
    End Sub

    Private Sub Staff_logs_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        RemoveBackgroundBlur()
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        ScanFingerPrint.ShowDialog()
        Button2_Click(Nothing, EventArgs.Empty)
    End Sub

    Private Sub Staff_logs_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Me.DoubleBuffered = True
        CenterWithinParent()
        EnsureBackgroundBlur()

        Connect()
        Dim readall As String =
            "SELECT L.Rec, L.T_date, L.Timelog, L.T_stat, S.Staffid, S.Fname, S.Mname, S.Lname, S.Extension " &
            "FROM Emp_logs AS L " &
            "INNER JOIN Staff_Tbl AS S ON S.Staffid = L.staff_id " &
            "WHERE L.T_date = CAST(GETDATE() AS date) " &
            "ORDER BY L.Timelog DESC, L.Rec DESC"
        readLogs(readall)
        DateTimePicker1.MaxDate = Date.Today
        DateTimePicker2.MaxDate = Date.Today
    End Sub

    Private Function FormatFullName(ByVal reader As IDataRecord) As String
        Dim parts = {
            If(IsDBNull(reader("Fname")), "", reader("Fname").ToString().Trim()),
            If(IsDBNull(reader("Mname")), "", reader("Mname").ToString().Trim()),
            If(IsDBNull(reader("Lname")), "", reader("Lname").ToString().Trim()),
            If(IsDBNull(reader("Extension")), "", reader("Extension").ToString().Trim())
        }
        Return String.Join(" ", parts.Where(Function(p) Not String.IsNullOrWhiteSpace(p)))
    End Function

    Sub readLogs(ByVal str As String, Optional ByVal parameters As List(Of SqlParameter) = Nothing)
        DataGridView1.Rows.Clear()

        If sqlconn Is Nothing OrElse String.IsNullOrWhiteSpace(sqlconn.ConnectionString) Then
            Connect()
        End If
        If sqlconn.State = ConnectionState.Closed Then
            sqlconn.Open()
        End If

        Using cmdLocal As New SqlCommand(str, sqlconn)
            If parameters IsNot Nothing Then
                For Each prm In parameters
                    cmdLocal.Parameters.Add(prm)
                Next
            End If

            Using reader As SqlDataReader = cmdLocal.ExecuteReader()
                While reader.Read()
                    Dim formattedDate As String = ""
                    If Not IsDBNull(reader("T_date")) Then
                        formattedDate = Convert.ToDateTime(reader("T_date")).ToString("MM/dd/yyyy")
                    End If

                    DataGridView1.Rows.Add(
                        reader("Rec"),
                        reader("Staffid"),
                        FormatFullName(reader),
                        formattedDate,
                        reader("Timelog"),
                        reader("T_stat")
                    )
                End While
            End Using
        End Using
    End Sub

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick
    End Sub

    Private Sub DateTimePicker1_ValueChanged(sender As Object, e As EventArgs)
    End Sub

    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        Dim readall As String =
            "SELECT L.Rec, L.T_date, L.Timelog, L.T_stat, S.Staffid, S.Fname, S.Mname, S.Lname, S.Extension " &
            "FROM Emp_logs AS L " &
            "INNER JOIN Staff_Tbl AS S ON S.Staffid = L.staff_id " &
            "WHERE L.T_date = CAST(GETDATE() AS date) " &
            "ORDER BY L.Timelog DESC, L.Rec DESC"

        readLogs(readall)
    End Sub

    Private Sub Button3_Click(sender As Object, e As EventArgs) Handles Button3.Click
        Dim readonduty As String =
            "WITH LatestLogs AS (" &
            " SELECT L.Rec, L.staff_id, L.Timelog, L.T_date, L.T_stat, " &
            " S.Staffid, S.Fname, S.Mname, S.Lname, S.Extension, " &
            " ROW_NUMBER() OVER (PARTITION BY L.staff_id ORDER BY L.Timelog DESC, L.Rec DESC) AS rn " &
            " FROM Emp_logs AS L " &
            " INNER JOIN Staff_Tbl AS S ON S.Staffid = L.staff_id " &
            " WHERE L.T_date = CAST(GETDATE() AS date) " &
            ") " &
            "SELECT Rec, Timelog, T_date, T_stat, Staffid, Fname, Mname, Lname, Extension " &
            "FROM LatestLogs " &
            "WHERE rn = 1 AND T_stat = 'IN' " &
            "ORDER BY Timelog DESC"

        readLogs(readonduty)
    End Sub

    Private Sub Button4_Click(sender As Object, e As EventArgs) Handles Button4.Click
        If DateTimePicker2.Value.Date < DateTimePicker1.Value.Date Then
            MessageBox.Show("End date cannot be earlier than start date.", "Invalid Date Range", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Dim baseSql As String =
            "SELECT L.Rec, L.T_date, L.Timelog, L.T_stat, S.Staffid, S.Fname, S.Mname, S.Lname, S.Extension " &
            "FROM Emp_logs AS L " &
            "INNER JOIN Staff_Tbl AS S ON S.Staffid = L.staff_id " &
            "WHERE L.T_date BETWEEN @StartDate AND @EndDate"

        Dim prms As New List(Of SqlParameter) From {
            New SqlParameter("@StartDate", SqlDbType.Date) With {.Value = DateTimePicker1.Value.Date},
            New SqlParameter("@EndDate", SqlDbType.Date) With {.Value = DateTimePicker2.Value.Date}
        }

        Dim searchText As String = TextBox1.Text.Trim()

        If ComboBox1.SelectedItem IsNot Nothing Then
            Select Case ComboBox1.SelectedIndex
                Case 0
                    baseSql &= " AND S.Staffid LIKE @SearchPattern"
                    prms.Add(New SqlParameter("@SearchPattern", SqlDbType.VarChar, 100) With {.Value = "%" & searchText & "%"})
                Case 1
                    baseSql &= " AND LTRIM(RTRIM(CONCAT(S.Fname, ' ', S.Mname, ' ', S.Lname, ' ', S.Extension))) LIKE @SearchPattern"
                    prms.Add(New SqlParameter("@SearchPattern", SqlDbType.VarChar, 200) With {.Value = "%" & searchText & "%"})
                Case 2
                    baseSql &= " AND L.T_stat = @StatusVal"
                    prms.Add(New SqlParameter("@StatusVal", SqlDbType.VarChar, 20) With {.Value = searchText})
            End Select
        End If

        baseSql &= " ORDER BY L.T_date DESC, L.Timelog DESC, L.Rec DESC"
        readLogs(baseSql, prms)
    End Sub
End Class