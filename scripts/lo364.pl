#!/usr/bin/perl
# Helper for install.sh, uninstall.sh and run-tests.sh on macOS and Linux. Perl comes with macOS and every
# common Linux, so setup needs nothing extra (on macOS, LibreOffice's own Python only runs inside LibreOffice).
# Uses only modules in Debian's minimal perl-base.
#   file-url <path>                          the file:// URL of a path
#   clear-overrides <xcu> [--skip SUBSTR]    removes saved values for the settings 364 LibreOffice manages
#   version                                  the project version, from extension/description.xml
#   json-get <file> <key>                    a string value from the install record
#   json-str <text>                          <text> as a JSON string
use strict;
use warnings;
use Cwd qw(abs_path);
use File::Basename qw(dirname);

my $ROOT = dirname(dirname(abs_path($0)));

sub slurp { my ($f) = @_; open(my $h, '<:raw', $f) or die "Cannot read $f: $!\n"; local $/; my $t = <$h>; close $h; $t }

sub file_url {
    my ($p) = @_;
    my $abs = abs_path($p) // $p;
    $abs =~ s{([^A-Za-z0-9/._~!\$&'()*+,;=:@-])}{sprintf('%%%02X', ord $1)}ge;
    "file://$abs";
}

# The rules from $ManagedSettings in common.ps1, so the Windows and Unix setups share one list.
sub managed_settings {
    my $ps = slurp("$ROOT/scripts/common.ps1");
    $ps =~ /^\$ManagedSettings = \@\((.*?)^\)/ms or die "No managed settings found in common.ps1\n";
    my @rules;
    for my $line (split /\n/, $1) {
        my @parts = map { s/''/'/gr } ($line =~ /'((?:[^']|'')*)'/g);
        push @rules, \@parts if @parts;
    }
    @rules;
}

# LibreOffice writes registrymodifications.xcu with one <item> per line, so items are removed line by line.
sub clear_overrides {
    my ($xcu, @skip) = @_;
    my @rules = grep { my $r = $_; !grep { index($r->[0], $_) >= 0 } @skip } managed_settings();
    my $text = slurp($xcu);
    my $removed = 0;
    $text =~ s{[ \t]*(<item\s[^>]*?oor:path="([^"]*)"[^>]*>.*?</item>)[ \t]*\r?\n?}{
        my ($all, $item, $path) = ($&, $1, $2);
        # Like common.ps1: only items whose value is a <prop> directly under <item>.
        my ($name) = $item =~ /^<item\b[^>]*>\s*<prop\s[^>]*?oor:name="([^"]*)"/;
        my $hit = 0;
        if (defined $name) {
            for my $r (@rules) {
                my ($re, @props) = @$r;
                if ($path =~ /$re/ && ($props[0] eq '*' || grep { $_ eq $name } @props)) { $hit = 1; last }
            }
        }
        $removed += $hit;
        $hit ? '' : $all;
    }gse;
    if ($removed) { open(my $h, '>:raw', $xcu) or die "Cannot write $xcu: $!\n"; print $h $text; close $h }
    $removed;
}

sub json_str {
    my ($s) = @_;
    $s =~ s/(["\\])/\\$1/g;
    $s =~ s/([\x00-\x1f])/sprintf('\\u%04x', ord $1)/ge;
    "\"$s\"";
}

my ($cmd, @args) = @ARGV;
$cmd //= '';
if    ($cmd eq 'file-url') { print file_url($args[0]), "\n" }
elsif ($cmd eq 'clear-overrides') {
    my ($xcu, @skip);
    while (@args) { my $a = shift @args; if ($a eq '--skip') { push @skip, shift @args } else { $xcu = $a } }
    print clear_overrides($xcu, @skip), "\n";
}
elsif ($cmd eq 'version') {
    slurp("$ROOT/extension/description.xml") =~ /<version\s+value="([^"]+)"/ or die "No version\n";
    print "$1\n";
}
elsif ($cmd eq 'json-get') {
    my $t = slurp($args[0]);
    if ($t =~ /"\Q$args[1]\E"\s*:\s*"((?:[^"\\]|\\.)*)"/) {
        my $v = $1; $v =~ s/\\u([0-9a-fA-F]{4})/chr hex $1/ge; $v =~ s/\\(.)/$1/g; print "$v\n";
    }
}
elsif ($cmd eq 'json-str') { print json_str($args[0]), "\n" }
elsif ($cmd eq 'rules') { print join("\t", @$_), "\n" for managed_settings() }
else { die "usage: lo364.pl file-url|clear-overrides|version|json-get|json-str|rules ...\n" }
