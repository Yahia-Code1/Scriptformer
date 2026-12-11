<?xml version="1.0" encoding="UTF-8"?>
<!-- XSLT 1 : page HTML d'un joueur et de ses parties.
     Entrée : un fichier joueur, par exemple Saves/Players/Willy.xml -->
<xsl:stylesheet version="1.0"
                xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
                xmlns:pl="http://www.example.org/player">

    <xsl:output method="html"/>

    <xsl:template match="/">
        <html>
            <head>
                <title>Page du joueur</title>
                <style>
                    body {background-color: powderblue;}
                    h1   {color: blue;}
                    table, th, td {border: 1px solid white; border-collapse: collapse;}
                    th, td {background-color: #96D4D4; padding: 5px;}
                </style>
            </head>
            <body>
                <h1>Joueur : <xsl:value-of select="//pl:player/@name"/></h1>
                <p>Meilleur score : <xsl:value-of select="//pl:statistics/@bestScore"/></p>
                <h2>Il a joué <xsl:value-of select="count(//pl:game)"/> parties</h2>
                <table>
                    <tr><th>Date</th><th>Score</th><th>Résultat</th><th>Fin</th></tr>
                    <xsl:apply-templates select="//pl:game"/>
                </table>
            </body>
        </html>
    </xsl:template>

    <!-- Une ligne du tableau pour chaque partie -->
    <xsl:template match="pl:game">
        <tr>
            <td><xsl:value-of select="@date"/></td>
            <td><xsl:value-of select="@score"/></td>
            <td><xsl:value-of select="@result"/></td>
            <td><xsl:value-of select="@ending"/></td>
        </tr>
    </xsl:template>

</xsl:stylesheet>
