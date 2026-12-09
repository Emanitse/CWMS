Imports System.Data.Sql
Imports System.Data.SqlClient
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Linq
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

Public Class Scan
    Private blurOverlay As BlurOverlayForm

    <DllImport("user32.dll", SetLastError:=True)>
    Private Shared Function SetWindowPos(hWnd As IntPtr,
                                         hWndInsertAfter As IntPtr,
                                         X As Integer,
                                         Y As Integer,
                                         cx As Integer,
                                         cy As Integer,
                                         uFlags As UInteger) As Boolean
    End Function

    Private Shared ReadOnly HWND_TOP As IntPtr = IntPtr.Zero
    Private Const SWP_NOSIZE As UInteger = &H1
    Private Const SWP_NOMOVE As UInteger = &H2
    Private Const SWP_NOACTIVATE As UInteger = &H10

    Private NotInheritable Class BlurOverlayForm
        Inherits Form

        Public Sub New(targetBounds As Rectangle,
                       Optional scaleDivisor As Integer = 6,
                       Optional overlayTint As Color = Nothing)
            Dim divisor As Integer = Math.Max(2, scaleDivisor)
            Dim tint As Color = If(overlayTint = Color.Empty, Color.FromArgb(75, 15, 23, 42), overlayTint)

            Dim w As Integer = Math.Max(1, targetBounds.Width)
            Dim h As Integer = Math.Max(1, targetBounds.Height)

            Dim snap As New Bitmap(w, h)
            Using gScreen As Graphics = Graphics.FromImage(snap)
                gScreen.CopyFromScreen(targetBounds.Location, Point.Empty, New Size(w, h))
            End Using

            Dim smallW As Integer = Math.Max(1, w \ divisor)
            Dim smallH As Integer = Math.Max(1, h \ divisor)
            Dim blurred As New Bitmap(w, h)

            Using smallBmp As New Bitmap(smallW, smallH)
                Using gSmall As Graphics = Graphics.FromImage(smallBmp)
                    gSmall.InterpolationMode = InterpolationMode.HighQualityBilinear
                    gSmall.DrawImage(snap, 0, 0, smallW, smallH)
                End Using

                Using gBlur As Graphics = Graphics.FromImage(blurred)
                    gBlur.InterpolationMode = InterpolationMode.HighQualityBicubic
                    gBlur.DrawImage(smallBmp, 0, 0, blurred.Width, blurred.Height)

                    Using dimBrush As New SolidBrush(tint)
                        gBlur.FillRectangle(dimBrush, 0, 0, blurred.Width, blurred.Height)
                    End Using
                End Using
            End Using

            snap.Dispose()

            Me.FormBorderStyle = FormBorderStyle.None
            Me.ShowInTaskbar = False
            Me.StartPosition = FormStartPosition.Manual
            Me.Location = targetBounds.Location
            Me.Size = New Size(w, h)
            Me.TopMost = False
            Me.Enabled = False
            Me.BackgroundImage = blurred
            Me.BackgroundImageLayout = ImageLayout.Stretch
        End Sub

        Protected Overrides ReadOnly Property ShowWithoutActivation As Boolean
            Get
                Return True
            End Get
        End Property
    End Class

    Private Function ResolveTargetDashboard() As Dashboard
        If TypeOf Me.Owner Is Dashboard Then
            Return DirectCast(Me.Owner, Dashboard)
        End If
        Return Application.OpenForms().OfType(Of Dashboard)().FirstOrDefault()
    End Function

    Private Function ResolveTargetPanel1() As Control
        If Me.Parent IsNot Nothing AndAlso Not Me.Parent.IsDisposed Then
            Return Me.Parent
        End If

        Dim dash As Dashboard = ResolveTargetDashboard()
        If dash IsNot Nothing AndAlso Not dash.IsDisposed Then
            Dim foundInDash = dash.Controls.Find("Panel1", True).FirstOrDefault()
            If foundInDash IsNot Nothing AndAlso Not foundInDash.IsDisposed Then
                Return foundInDash
            End If
        End If

        If Me.Owner IsNot Nothing AndAlso Not Me.Owner.IsDisposed AndAlso Me.Owner.IsHandleCreated Then
            Dim foundInOwner = Me.Owner.Controls.Find("Panel1", True).FirstOrDefault()
            If foundInOwner IsNot Nothing AndAlso Not foundInOwner.IsDisposed Then
                Return foundInOwner
            End If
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
        Dim dash As Dashboard = ResolveTargetDashboard()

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
        ElseIf dash IsNot Nothing AndAlso Not dash.IsDisposed Then
            Dim x As Integer = dash.Left + (dash.Width - Me.Width) \ 2
            Dim y As Integer = dash.Top + (dash.Height - Me.Height) \ 2

            Dim workArea As Rectangle = Screen.FromControl(dash).WorkingArea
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

    Private Sub PositionScanForm()
        CenterWithinPanel1()
    End Sub

    Private Sub SyncBackdropZOrder()
        If blurOverlay IsNot Nothing AndAlso Not blurOverlay.IsDisposed AndAlso
           blurOverlay.IsHandleCreated AndAlso Me.IsHandleCreated Then
            SetWindowPos(Me.Handle, HWND_TOP, 0, 0, 0, 0,
                         SWP_NOMOVE Or SWP_NOSIZE Or SWP_NOACTIVATE)
            SetWindowPos(blurOverlay.Handle, Me.Handle, 0, 0, 0, 0,
                         SWP_NOMOVE Or SWP_NOSIZE Or SWP_NOACTIVATE)
        End If
    End Sub

    Protected Overrides Sub WndProc(ByRef m As Message)
        MyBase.WndProc(m)
        If m.Msg = &H6 OrElse m.Msg = &H47 Then
            SyncBackdropZOrder()
        End If
    End Sub

    Private Sub ShowBlurBackdrop()
        Dim p1 As Control = ResolveTargetPanel1()
        Dim targetBounds As Rectangle

        If p1 IsNot Nothing AndAlso p1.Visible AndAlso p1.Width > 0 AndAlso p1.Height > 0 Then
            targetBounds = p1.RectangleToScreen(p1.ClientRectangle)
        Else
            Dim dash As Dashboard = ResolveTargetDashboard()
            If dash IsNot Nothing AndAlso Not dash.IsDisposed Then
                targetBounds = New Rectangle(dash.PointToScreen(Point.Empty), dash.ClientSize)
            Else
                targetBounds = Screen.FromRectangle(Me.Bounds).Bounds
            End If
        End If

        If blurOverlay Is Nothing OrElse blurOverlay.IsDisposed Then
            Me.Opacity = 0
            Application.DoEvents()

            blurOverlay = New BlurOverlayForm(targetBounds)
            blurOverlay.Show()

            Me.Opacity = 1
        Else
            blurOverlay.Bounds = targetBounds
            If Not blurOverlay.Visible Then
                blurOverlay.Show()
            End If
        End If

        SyncBackdropZOrder()
        Me.Activate()
        If txtScan IsNot Nothing AndAlso Not txtScan.IsDisposed Then
            txtScan.Focus()
        End If
    End Sub

    Private Sub CloseBlurBackdrop()
        If blurOverlay IsNot Nothing Then
            If Not blurOverlay.IsDisposed Then
                If blurOverlay.BackgroundImage IsNot Nothing Then
                    Dim img As Image = blurOverlay.BackgroundImage
                    blurOverlay.BackgroundImage = Nothing
                    img.Dispose()
                End If
                blurOverlay.Close()
                blurOverlay.Dispose()
            End If
            blurOverlay = Nothing
        End If
    End Sub

    Private Sub Scan_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        PositionScanForm()
        ShowBlurBackdrop()
        txtScan.Focus()
    End Sub

    Private Sub Scan_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        PositionScanForm()
        SyncBackdropZOrder()
        txtScan.Focus()
    End Sub

    Private Sub Scan_Resize(sender As Object, e As EventArgs) Handles Me.Resize
        PositionScanForm()
        SyncBackdropZOrder()
    End Sub

    Private Sub Scan_Activated(sender As Object, e As EventArgs) Handles Me.Activated
        SyncBackdropZOrder()
    End Sub

    Private Sub Scan_VisibleChanged(sender As Object, e As EventArgs) Handles Me.VisibleChanged
        If Not Me.Visible AndAlso blurOverlay IsNot Nothing AndAlso Not blurOverlay.IsDisposed Then
            blurOverlay.Hide()
        End If
    End Sub

    Private Sub Scan_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        CloseBlurBackdrop()
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        CloseBlurBackdrop()
        Me.Close()
    End Sub

    Private Sub txtScan_TextChanged(sender As Object, e As EventArgs) Handles txtScan.TextChanged

    End Sub

    Private Sub txtScan_KeyDown(sender As Object, e As KeyEventArgs) Handles txtScan.KeyDown
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True

            If txtScan.TextLength = 13 Then
                str = "Select * from Customer_tbl where CID = @CID"
                Using cmdLookup As New SqlCommand(str, sqlconn)
                    cmdLookup.Parameters.Add("@CID", SqlDbType.VarChar, 50).Value = txtScan.Text.Trim()
                    Using reader As SqlDataReader = cmdLookup.ExecuteReader()
                        While reader.Read()
                            With Transaction
                                .TextBox2.Text = reader("CID").ToString()
                                .TextBox3.Text = String.Join(" ", {
                                    reader("FName").ToString().Trim(),
                                    reader("Lname").ToString().Trim(),
                                    reader("Extension").ToString().Trim()
                                }.Where(Function(p) Not String.IsNullOrWhiteSpace(p)))
                            End With
                        End While
                    End Using
                End Using

                CloseBlurBackdrop()
                Me.Hide()
                Transaction.ShowDialog()
                txtScan.Clear()
            Else
                MsgBox("Invalid QRCOde")
                txtScan.Clear()
                txtScan.Focus()
            End If
        End If
    End Sub

    Private Sub Scan_Click(sender As Object, e As EventArgs) Handles Me.Click
        txtScan.Focus()
    End Sub

    Private Sub LinkLabel1_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles LinkLabel1.LinkClicked
        CloseBlurBackdrop()
        Me.Hide()
        Transaction.ShowDialog(Dashboard)
        txtScan.Clear()
    End Sub
End Class