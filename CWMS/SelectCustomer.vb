Imports System.Data.Sql
Imports System.Data.SqlClient
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.IO
Imports System.Linq
Imports System.Runtime.InteropServices
Imports System.Windows.Forms
Imports System.Windows.Interop

Public Class SelectCustomer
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

    Private Const SWP_NOSIZE As UInteger = &H1
    Private Const SWP_NOMOVE As UInteger = &H2
    Private Const SWP_NOACTIVATE As UInteger = &H10

    Private NotInheritable Class BlurOverlayForm
        Inherits Form

        Public Sub New(sourceControl As Control,
                       targetBounds As Rectangle,
                       Optional scaleDivisor As Integer = 6,
                       Optional overlayTint As Color = Nothing)
            Dim divisor As Integer = Math.Max(2, scaleDivisor)
            Dim tint As Color = If(overlayTint = Color.Empty, Color.FromArgb(75, 15, 23, 42), overlayTint)

            Dim w As Integer = Math.Max(1, targetBounds.Width)
            Dim h As Integer = Math.Max(1, targetBounds.Height)

            Dim snap As New Bitmap(w, h)
            If sourceControl IsNot Nothing AndAlso Not sourceControl.IsDisposed Then
                sourceControl.DrawToBitmap(snap, New Rectangle(0, 0, w, h))
            Else
                Using gScreen As Graphics = Graphics.FromImage(snap)
                    gScreen.CopyFromScreen(targetBounds.Location, Point.Empty, New Size(w, h))
                End Using
            End If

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
            Me.BackgroundImage = blurred
            Me.BackgroundImageLayout = ImageLayout.Stretch
        End Sub

        Protected Overrides ReadOnly Property ShowWithoutActivation As Boolean
            Get
                Return True
            End Get
        End Property
    End Class

    Private Function ResolveTargetPanel1() As Control
        Dim dashForm As Dashboard = Application.OpenForms().OfType(Of Dashboard)().FirstOrDefault()
        If dashForm IsNot Nothing AndAlso Not dashForm.IsDisposed Then
            Dim foundInDash = dashForm.Controls.Find("Panel1", True).FirstOrDefault()
            If foundInDash IsNot Nothing AndAlso Not foundInDash.IsDisposed Then
                Return foundInDash
            End If
        End If

        If Me.Owner IsNot Nothing AndAlso Not Me.Owner.IsDisposed Then
            Dim foundInOwner = Me.Owner.Controls.Find("Panel1", True).FirstOrDefault()
            If foundInOwner IsNot Nothing AndAlso Not foundInOwner.IsDisposed Then
                Return foundInOwner
            End If
        End If

        Return Nothing
    End Function

    Private Function ResolveBackdropBounds() As Rectangle
        Dim p1 As Control = ResolveTargetPanel1()
        If p1 IsNot Nothing AndAlso p1.Visible AndAlso p1.Width > 0 AndAlso p1.Height > 0 Then
            Return p1.RectangleToScreen(p1.ClientRectangle)
        End If

        Dim dashForm As Dashboard = Application.OpenForms().OfType(Of Dashboard)().FirstOrDefault()
        If dashForm IsNot Nothing AndAlso Not dashForm.IsDisposed Then
            Return New Rectangle(dashForm.PointToScreen(Point.Empty), dashForm.ClientSize)
        End If

        If Me.Owner IsNot Nothing AndAlso Not Me.Owner.IsDisposed Then
            Return New Rectangle(Me.Owner.PointToScreen(Point.Empty), Me.Owner.ClientSize)
        End If

        Return Screen.FromRectangle(Me.Bounds).Bounds
    End Function

    Private Sub CenterWithinPanel1()
        Me.StartPosition = FormStartPosition.Manual
        Dim targetRect As Rectangle = ResolveBackdropBounds()
        Dim x As Integer = targetRect.Left + (targetRect.Width - Me.Width) \ 2
        Dim y As Integer = targetRect.Top + (targetRect.Height - Me.Height) \ 2
        Me.Location = New Point(x, y)
    End Sub

    Private Sub SyncBackdropZOrder()
        If blurOverlay IsNot Nothing AndAlso Not blurOverlay.IsDisposed AndAlso
           blurOverlay.IsHandleCreated AndAlso Me.IsHandleCreated Then
            SetWindowPos(blurOverlay.Handle, Me.Handle, 0, 0, 0, 0,
                         SWP_NOMOVE Or SWP_NOSIZE Or SWP_NOACTIVATE)
        End If
    End Sub

    Private Sub ShowBlurBackdrop()
        Dim p1 As Control = ResolveTargetPanel1()
        Dim targetBounds As Rectangle = ResolveBackdropBounds()

        If blurOverlay Is Nothing OrElse blurOverlay.IsDisposed Then
            blurOverlay = New BlurOverlayForm(p1, targetBounds)
            blurOverlay.Show()
        Else
            blurOverlay.Bounds = targetBounds
            If Not blurOverlay.Visible Then
                blurOverlay.Show()
            End If
        End If

        SyncBackdropZOrder()
        Me.Activate()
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

    Private Sub SelectCustomer_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        readcustomer()
        CenterWithinPanel1()
        ShowBlurBackdrop()
    End Sub

    Private Sub SelectCustomer_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        CenterWithinPanel1()
        SyncBackdropZOrder()
    End Sub

    Private Sub SelectCustomer_Activated(sender As Object, e As EventArgs) Handles Me.Activated
        SyncBackdropZOrder()
    End Sub

    Private Sub SelectCustomer_VisibleChanged(sender As Object, e As EventArgs) Handles Me.VisibleChanged
        If Me.Visible AndAlso Not Me.IsDisposed Then
            CenterWithinPanel1()
            ShowBlurBackdrop()
        ElseIf Not Me.Visible AndAlso blurOverlay IsNot Nothing AndAlso Not blurOverlay.IsDisposed Then
            blurOverlay.Hide()
        End If
    End Sub

    Private Sub SelectCustomer_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        CloseBlurBackdrop()
    End Sub

    Sub readcustomer()
        DataGridView1.Rows.Clear()

        str = "Select * from Customer_tbl order by CID ASC"
        cmd = New SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader
        While dr.Read
            DataGridView1.Rows.Add(dr("CID"), dr("FName") + " " + dr("Lname") + " " + dr("Extension"), "Select")
        End While
        dr.Close()
        cmd.Dispose()
    End Sub

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick
        Dim i As Integer = DataGridView1.CurrentRow.Index
        If e.ColumnIndex = 2 Then
            With Transaction
                .TextBox2.Text = DataGridView1.Item(0, i).Value
                .TextBox3.Text = DataGridView1.Item(1, i).Value
                .readvehicle()
            End With

            CloseBlurBackdrop()
            Me.Close()
        End If
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        CloseBlurBackdrop()
        Me.Close()
    End Sub

    Private Sub TextBox1_TextChanged(sender As Object, e As EventArgs) Handles TextBox1.TextChanged

    End Sub

    Private Sub TextBox1_KeyPress(sender As Object, e As KeyPressEventArgs) Handles TextBox1.KeyPress

        If TextBox1.Text = "" Then
            readcustomer()
        Else
            DataGridView1.Rows.Clear()
            If ComboBox1.SelectedIndex = 0 Then
                str = "Select * from Customer_tbl where Fname like '%" & Me.TextBox1.Text.Trim & "%'"
            ElseIf ComboBox1.SelectedIndex = 1 Then
                str = "Select * from Customer_tbl where Lname like '%" & Me.TextBox1.Text.Trim & "%'"
            End If

            cmd = New SqlCommand(str, sqlconn)
            dr = cmd.ExecuteReader
            While dr.Read
                DataGridView1.Rows.Add(dr("CID"), dr("FName") + " " + dr("Lname") + " " + dr("Extension"), "Select")
            End While
            dr.Close()
            cmd.Dispose()
        End If

    End Sub
End Class